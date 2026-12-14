using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Host.Runtime.Configuration;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Models;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>
/// Confirms and commits the current attempt without resolving the background recovery workflow.
/// </summary>
/// <param name="sessions">The sessions supplied for this operation.</param>
/// <param name="probe">The probe supplied for this operation.</param>
/// <param name="queueRepository">The queue repository dependency used by this boundary.</param>
/// <param name="options">The configured typed options consumed by this boundary.</param>
/// <param name="logger">The structured logger used at this operation boundary.</param>
public sealed class TrackStartRecovery(
    GuildPlaybackSessions sessions,
    PlaybackRemoteProbe probe,
    IQueueRepository queueRepository,
    IOptions<PlaybackLifecycleOptions> options,
    ILogger<TrackStartRecovery> logger) : ITrackStartRecovery
{
    Task<bool> ITrackStartRecovery.TryConfirmAsync(TrackStartRequest request, ControlReservation reservation, long itemId, PreparedTrack track) =>
        sessions.ResolvePlayerSession(request.Session) is { } session
            ? TryConfirmStartAsync(session, reservation, request.OperationId, itemId, track.NodeSessionId, track.EncodedTrack, track.PreviousEncodedTrack)
            : Task.FromResult(false);

    Task<bool> ITrackStartRecovery.CommitAsync(TrackStartRequest request, long itemId, string serializedTrack) =>
        sessions.ResolvePlayerSession(request.Session) is { } session
            ? CommitKnownStartAsync(session, itemId, request.OperationId, serializedTrack, request.Reason,
                request.Resume?.Position, request.Resume?.IsPaused ?? false)
            : Task.FromResult(false);

    /// <summary>
    /// Checks remote player evidence to determine whether a durable pending start succeeded.
    /// </summary>
    /// <param name="session">The captured player generation whose ownership must remain current.</param>
    /// <param name="reservation">The caller&apos;s exclusive control reservation, when one is supplied.</param>
    /// <param name="operationId">The correlation identifier of the playback or command operation.</param>
    /// <param name="queueItemId">The durable queue-item identity used for playback and persistence correlation.</param>
    /// <param name="nodeSessionId">The Lavalink node-session identity associated with the player.</param>
    /// <param name="encodedTrack">The encoded track supplied for this operation.</param>
    /// <param name="previousEncodedTrack">The previous encoded track supplied for this operation.</param>
    /// <returns>A task yielding whether the requested check or operation succeeded.</returns>
    private async Task<bool> TryConfirmStartAsync(
        PlaybackSession session,
        ControlReservation reservation,
        Guid operationId,
        long queueItemId,
        string nodeSessionId,
        string encodedTrack,
        string? previousEncodedTrack)
    {
        // Same-track replacement cannot be disambiguated by a snapshot.

        if (encodedTrack == previousEncodedTrack
            || session.Player.SessionId != nodeSessionId
            || !sessions.IsAttemptCurrent(session, reservation, operationId, queueItemId, encodedTrack))
        {
            return false;
        }

        using var deadline = new CancellationTokenSource(options.Value.LeaveDeadline);
        try
        {
            var matches = await probe.IsPlayingAsync(nodeSessionId, session.GuildId, encodedTrack, deadline.Token);
            return matches
                && session.Player.SessionId == nodeSessionId
                && sessions.IsAttemptCurrent(session, reservation, operationId, queueItemId, encodedTrack);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Remote start remains uncertain. Guild={GuildId} OperationId={OperationId}", session.GuildId, operationId);
            return false;
        }
    }

    /// <summary>
    /// Commits an observed remote start to queue and current-track persistence under the session fence.
    /// </summary>
    /// <param name="session">The captured player generation whose ownership must remain current.</param>
    /// <param name="queueItemId">The durable queue-item identity used for playback and persistence correlation.</param>
    /// <param name="operationId">The correlation identifier of the playback or command operation.</param>
    /// <param name="serializedTrack">The serialized track supplied for this operation.</param>
    /// <param name="reason">The reason supplied for this operation.</param>
    /// <param name="initialPosition">The recovery position to commit atomically with the confirmed start, or null for zero.</param>
    /// <param name="initiallyPaused">Whether the confirmed remote start was restored in a paused state.</param>
    /// <returns>A task yielding whether the requested check or operation succeeded.</returns>
    private async Task<bool> CommitKnownStartAsync(
        PlaybackSession session,
        long queueItemId,
        Guid operationId,
        string serializedTrack,
        PlaybackStartReason reason,
        TimeSpan? initialPosition = null,
        bool initiallyPaused = false)
    {
        using var deadline = new CancellationTokenSource(options.Value.LeaveDeadline);
        // Idempotent persistence retry only. Never retry PlayAsync here.
        for (var attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                return await sessions.MutateAsync(session, async () =>
                {
                    if (!await queueRepository.ConfirmStartTransportAsync(session.GuildId, queueItemId, operationId, deadline.Token))
                    {
                        return false;
                    }

                    var eventName = reason == PlaybackStartReason.Previous
                        ? MobileRealtimeEventNames.PlaybackPreviousStarted
                        : MobileRealtimeEventNames.PlaybackStarted;
                    return await queueRepository.CompleteStartAsync(session.GuildId, queueItemId, operationId, serializedTrack, eventName,
                        clearSourceMetadata: reason == PlaybackStartReason.Reload, initialPosition: initialPosition,
                        initiallyPaused: initiallyPaused, cancellationToken: deadline.Token);
                });
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Known start commit pending. Guild={GuildId} OperationId={OperationId} Attempt={Attempt}", session.GuildId, operationId, attempt + 1);
                if (deadline.IsCancellationRequested || !sessions.IsCurrent(session))
                {
                    return false;
                }
            }
        }
        return false;
    }

}
