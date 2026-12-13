using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;

namespace MelodiasMario.Playback.Core.Playback.Internal;

/// <summary>Starts a single claimed occurrence under the guild reservation. Only persistence may retry.</summary>
public sealed class TrackStarter(
    IPlaybackStartSessions sessions,
    IQueueRepository queueRepository,
    ITrackStartTransport transport,
    ITrackStartRecovery recovery)
{
    public async Task<PlaybackStartResult> StartAsync(TrackStartRequest request, IPlaybackFeedback feedback, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (request.Resume is { } resume && (resume.Position < TimeSpan.Zero || resume.Position.TotalSeconds > int.MaxValue))
        {
            throw new ArgumentOutOfRangeException(nameof(request), "Recovery position is outside supported storage bounds.");
        }

        ControlReservation? owned = null;
        try
        {
            var reservation = request.Reservation ?? (owned = sessions.ReserveControl(request.Session, $"Start:{request.Reason}"));
            sessions.ValidateControl(request.Session, reservation);
            sessions.BeginAttempt(request.Session, request.OperationId, reservation,
                replace: request.Reason is PlaybackStartReason.Previous or PlaybackStartReason.SkipTo);
            return await StartCoreAsync(request, reservation, feedback, cancellationToken);
        }
        catch (PlaybackOperationBusyException)
        {
            return new(PlaybackStartStatus.Busy, request.OperationId);
        }
        catch (PlaybackSessionExpiredException)
        {
            return new(PlaybackStartStatus.Superseded, request.OperationId);
        }
        finally
        {
            if (owned is not null)
            {
                sessions.ReleaseControl(owned);
            }
        }
    }

    private async Task<PlaybackStartResult> StartCoreAsync(
        TrackStartRequest request, ControlReservation reservation, IPlaybackFeedback feedback, CancellationToken cancellationToken)
    {
        var session = request.Session;
        var operationId = request.OperationId;
        QueueStartClaim? claim = null;
        var dispatched = false;
        var started = false;
        try
        {
            var selection = await sessions.MutateAsync(session, () => request.ExpectedIds is null
                ? queueRepository.ClaimForStartAsync(session.GuildId, operationId, request.QueueItemId, cancellationToken)
                : queueRepository.ClaimForSkipToAsync(session.GuildId, operationId, request.QueueItemId!.Value, request.ExpectedIds, cancellationToken));
            if (selection.Status != QueueClaimStatus.Claimed)
            {
                sessions.AbandonAttempt(session, operationId);
                return new(selection.Status == QueueClaimStatus.Empty ? PlaybackStartStatus.Empty : PlaybackStartStatus.Busy, operationId);
            }

            claim = selection.Claim ?? throw new InvalidOperationException("Claimed result has no claim.");
            var id = claim.Item.Id;
            var serialized = request.Replacement ?? claim.Item.TrackIdentifier;
            await sessions.RunTransportAsync(session, async () =>
            {
                var track = await transport.PrepareAsync(session, serialized, request.Resume, cancellationToken);
                var bound = await sessions.MutateAsync(session, () => queueRepository.BindStartNodeAsync(
                    session.GuildId, id, operationId, track.NodeAddress, track.NodeSessionId, cancellationToken));
                if (!bound)
                {
                    throw new InvalidOperationException("Start claim ownership changed.");
                }

                sessions.ValidateControl(session, reservation);
                if (!track.IsCurrent())
                {
                    throw new PlaybackSessionExpiredException();
                }

                cancellationToken.ThrowIfCancellationRequested();
                sessions.BindAttempt(session, operationId, id, track.EncodedTrack);
                dispatched = true;
                try
                {
                    await track.DispatchAsync(cancellationToken);
                }
                catch (Exception exception)
                {
                    // A timed-out or cancelled write can still have reached the node.
                    if (!await recovery.TryConfirmAsync(request, reservation, id, track))
                    {
                        throw;
                    }

                    feedback.Report(exception, operationId, "ConfirmedAfterTransportFailure");
                }

                started = true;
                return true;
            });

            try
            {
                if (!await recovery.CommitAsync(request, id, serialized))
                {
                    return new(PlaybackStartStatus.StartedStatePending, operationId, id);
                }
            }
            finally
            {
                // A proven remote start may already have ended while durable completion was pending.
                sessions.CompleteAttempt(session, operationId);
            }

            if (sessions.IsCurrent(session))
            {
                try
                {
                    await feedback.NowPlayingAsync(serialized, id, request.Resume?.Position, cancellationToken);
                }
                catch (Exception exception)
                {
                    feedback.Report(exception, operationId, "Notify");
                }
            }

            return new(PlaybackStartStatus.Started, operationId, id);
        }
        catch (Exception exception)
        {
            feedback.Report(exception, operationId, dispatched ? "DispatchOrCommit" : "Prepare");
            if (dispatched)
            {
                return new(started ? PlaybackStartStatus.StartedStatePending : PlaybackStartStatus.Unknown, operationId, claim?.Item.Id);
            }

            if (claim is not null)
            {
                try
                {
                    var skip = exception is InvalidTrackEncodingException && request.Replacement is null;
                    if (!await queueRepository.ReleaseStartAsync(session.GuildId, claim.Item.Id, operationId, skip, CancellationToken.None))
                    {
                        return new(PlaybackStartStatus.Unknown, operationId, claim.Item.Id);
                    }
                }
                catch (Exception releaseError)
                {
                    feedback.Report(releaseError, operationId, "Release");
                    return new(PlaybackStartStatus.Unknown, operationId, claim.Item.Id);
                }
            }

            sessions.AbandonAttempt(session, operationId);
            if (exception is OperationCanceledException && cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            return new(exception is PlaybackSessionExpiredException ? PlaybackStartStatus.Superseded : PlaybackStartStatus.NotStarted,
                operationId, claim?.Item.Id);
        }
    }
}
