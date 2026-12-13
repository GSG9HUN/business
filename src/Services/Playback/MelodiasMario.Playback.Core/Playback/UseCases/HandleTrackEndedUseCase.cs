using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback.Internal;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Queue;

namespace MelodiasMario.Playback.Core.Playback.UseCases;

/// <summary>Claims completion once before allowing any continuation effects.</summary>
public sealed class HandleTrackEndedUseCase(
    IPlaybackStartSessions sessions,
    IQueueRepository queueRepository,
    PlaybackContinuation continuation)
{
    public async Task<PlaybackStartResult?> ExecuteAsync(PlaybackSession session, PlaybackOccurrence occurrence,
        PlaybackEndReason reason, IPlaybackContinuationContext context, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(reason) || !sessions.IsCurrent(session))
        {
            return null;
        }

        var reservation = await sessions.ReserveControlAsync(session, "TrackEnded", cancellationToken);
        try
        {
            var accepted = await sessions.MutateAsync(session, () => queueRepository.CompleteAttemptAsync(
                session.GuildId, occurrence.QueueItemId, occurrence.AttemptId, reason == PlaybackEndReason.Finished, cancellationToken));
            if (!accepted)
            {
                return null;
            }

            var item = await queueRepository.GetByIdAsync(occurrence.QueueItemId, cancellationToken);
            sessions.ValidateControl(session, reservation);
            if (item is null || item.GuildId != session.GuildId || item.Id != occurrence.QueueItemId)
            {
                return null;
            }

            context.ObserveEnded(item);
            return await continuation.ContinueAsync(session, reservation, item, reason, context, cancellationToken);
        }
        finally
        {
            sessions.ReleaseControl(reservation);
        }
    }
}
