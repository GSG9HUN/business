using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback.Internal;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Queue;

namespace MelodiasMario.Playback.Core.Playback.UseCases;

public sealed class PreviousTrackUseCase(
    IPlaybackControlSessions sessions,
    IQueueRepository queueRepository,
    TrackStarter trackStarter)
{
    public async Task<PlaybackStartResult> ExecuteAsync(PlaybackSession session, IPlaybackFeedback feedback, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var reservation = sessions.ReserveControl(session, "Previous");
        try
        {
            var previous = await queueRepository.GetPreviousItemAsync(session.GuildId, cancellationToken);
            sessions.ValidateControl(session, reservation);
            if (previous is null || previous.GuildId != session.GuildId)
            {
                return new(PlaybackStartStatus.Empty, Guid.NewGuid());
            }

            return await trackStarter.StartAsync(new(session, Guid.NewGuid(), PlaybackStartReason.Previous,
                previous.Id, Reservation: reservation), feedback, cancellationToken);
        }
        finally
        {
            sessions.ReleaseControl(reservation);
        }
    }
}
