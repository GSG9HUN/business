using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Core.Playback;

/// <summary>Extends the existing session owner with correlated playback attempts.</summary>
public interface IPlaybackStartSessions : IPlaybackControlSessions
{
    Task<ControlReservation> ReserveControlAsync(PlaybackSession session, string operationName, CancellationToken cancellationToken = default);
    bool TryConfirmStop(PlaybackSession session, PlaybackOccurrence occurrence);
    void MarkStopUncertain(PlaybackSession session, PlaybackOccurrence occurrence);
    void BeginAttempt(PlaybackSession session, Guid operationId, ControlReservation reservation, bool replace = false);
    void BindAttempt(PlaybackSession session, Guid operationId, long queueItemId, string encodedTrack);
    void CompleteAttempt(PlaybackSession session, Guid operationId);
    void AbandonAttempt(PlaybackSession session, Guid operationId);
}
