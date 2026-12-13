using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.Internal;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Queue.Models;

namespace MelodiasMario.Playback.Core.Queue.UseCases;

/// <summary>Authorizes the captured attempt and binds a one-based selection to the complete waiting order.</summary>
public sealed class SkipToQueueItemUseCase(
    IPlaybackControlSessions sessions,
    IQueueRepository queueRepository,
    TrackStarter trackStarter)
{
    public async Task<PlaybackStartResult?> ExecuteAsync(PlaybackSession session, ControlReservation reservation,
        int position, Func<CancellationToken, Task<bool>> canSkipDirectly, IPlaybackFeedback feedback, CancellationToken cancellationToken)
    {
        sessions.ValidateControl(session, reservation);
        var attempt = sessions.GetReadyAttemptId(session);
        if (!await canSkipDirectly(cancellationToken))
        {
            return null;
        }

        sessions.ValidateControl(session, reservation);
        var snapshot = await queueRepository.GetQueuedItemsAsync(session.GuildId, cancellationToken);
        sessions.ValidateControl(session, reservation);
        if (sessions.GetReadyAttemptId(session) != attempt)
        {
            return new(PlaybackStartStatus.Superseded, Guid.NewGuid());
        }

        var ids = snapshot.Where(item => item.GuildId == session.GuildId && item.State == QueueItemState.Queued)
            .Select(item => item.Id).ToArray();
        if (position < 1 || position > ids.Length)
        {
            return new(PlaybackStartStatus.Empty, Guid.NewGuid());
        }

        return await trackStarter.StartAsync(new(session, Guid.NewGuid(), PlaybackStartReason.SkipTo, ids[position - 1],
            Reservation: reservation, ExpectedIds: ids), feedback, cancellationToken);
    }
}
