using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Core.Queue.UseCases;

namespace MelodiasMario.Playback.Core.Playback.Internal;

/// <summary>Serializes one batch against the captured generation and shares the priority reservation with an idle start.</summary>
public sealed class PlaybackQueueWriter(
    IPlaybackStartSessions sessions,
    AddToQueueUseCase addToQueueUseCase,
    ITrackStartTransport transport,
    TrackStarter trackStarter)
{
    public async Task<PlaybackStartResult> EnqueueAsync(PlaybackSession session, Guid operationId,
        IReadOnlyList<QueueItemToEnqueue> items, bool priority, IPlaybackFeedback feedback, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (items.Count == 0)
        {
            return new(PlaybackStartStatus.NotStarted, operationId);
        }

        ControlReservation? reservation = null;
        try
        {
            if (priority)
            {
                reservation = sessions.ReserveControl(session, "PlayNext");
            }

            await sessions.MutateAsync(session, async () =>
            {
                await addToQueueUseCase.ExecuteAsync(session.GuildId, items, priority, cancellationToken);
                return true;
            });
            if (!sessions.IsCurrent(session))
            {
                return new(PlaybackStartStatus.Superseded, operationId);
            }

            if (reservation is not null)
            {
                sessions.ValidateControl(session, reservation);
            }

            if (!transport.HasCurrentTrack(session))
            {
                var reason = priority ? PlaybackStartReason.QueueNext : PlaybackStartReason.First;
                return await trackStarter.StartAsync(new(session, operationId, reason, Reservation: reservation), feedback, cancellationToken);
            }

            try
            {
                await feedback.QueuedAsync(items[0], items.Count, priority, cancellationToken);
            }
            catch (Exception exception)
            {
                feedback.Report(exception, operationId, "NotifyQueued");
            }

            return new(PlaybackStartStatus.Queued, operationId);
        }
        catch (QueueCapacityExceededException)
        {
            return new(PlaybackStartStatus.QueueFull, operationId);
        }
        catch (PlaybackOperationBusyException)
        {
            return new(PlaybackStartStatus.Busy, operationId);
        }
        catch (PlaybackSessionExpiredException)
        {
            return new(PlaybackStartStatus.Superseded, operationId);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            feedback.Report(exception, operationId, "Enqueue");
            return new(PlaybackStartStatus.Unknown, operationId);
        }
        finally
        {
            if (reservation is not null)
            {
                sessions.ReleaseControl(reservation);
            }
        }
    }
}
