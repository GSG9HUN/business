using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;

namespace MelodiasMario.Playback.Core.Playback.Internal;

/// <summary>Only a confirmed empty queue allows the next fallback. Pending and uncertain starts are terminal.</summary>
public sealed class PlaybackContinuation(
    IPlaybackStartSessions sessions,
    IQueueRepository queueRepository,
    IRepeatModeRepository repeatModeRepository,
    TrackStarter trackStarter)
{
    internal async Task<PlaybackStartResult> ContinueAsync(PlaybackSession session, ControlReservation reservation,
        QueueItemRecord item, PlaybackEndReason reason, IPlaybackContinuationContext context, CancellationToken cancellationToken)
    {
        Task<PlaybackStartResult> StartAsync(PlaybackStartReason start = PlaybackStartReason.QueueNext,
            long? id = null, string? replacement = null) =>
            trackStarter.StartAsync(new(session, Guid.NewGuid(), start, id, replacement, reservation), context.Feedback, cancellationToken);

        var guildId = session.GuildId;
        if (reason == PlaybackEndReason.LoadFailed)
        {
            var replacement = await context.ReloadAsync(item);
            sessions.ValidateControl(session, reservation);
            if (replacement is not null)
            {
                return await StartAsync(PlaybackStartReason.Reload, item.Id, replacement);
            }

            await sessions.MutateAsync(session, async () =>
            {
                await context.ReportLoadFailureAsync(item);
                return true;
            });
        }

        if (reason == PlaybackEndReason.Finished && await repeatModeRepository.GetAsync(guildId, cancellationToken) == RepeatMode.One)
        {
            return await StartAsync(PlaybackStartReason.RepeatCurrent, item.Id);
        }

        var next = await StartAsync();
        if (next.Status != PlaybackStartStatus.Empty)
        {
            return next;
        }

        // The repository checks the current repeat flag and restarts the batch atomically.
        if (await sessions.MutateAsync(session, () => queueRepository.RestartActiveBatchAsync(guildId, cancellationToken)))
        {
            next = await StartAsync(PlaybackStartReason.RepeatList);
            if (next.Status != PlaybackStartStatus.Empty)
            {
                return next;
            }
        }

        if (reason == PlaybackEndReason.Finished)
        {
            sessions.ValidateControl(session, reservation);
            await context.TryRecommendAsync(item, cancellationToken);
            // Also pick up manual requests appended while the provider was in flight.
            next = await StartAsync();
            if (next.Status != PlaybackStartStatus.Empty)
            {
                return next;
            }
        }

        var closed = await sessions.MutateAsync(session, async () =>
        {
            if (!await queueRepository.CloseBatchIfIdleAsync(guildId, cancellationToken))
            {
                return false;
            }

            await context.ClearCurrentAsync();
            return true;
        });
        if (!closed)
        {
            return await StartAsync();
        }

        sessions.ValidateControl(session, reservation);
        await context.NotifyEmptyAsync();
        return next;
    }
}
