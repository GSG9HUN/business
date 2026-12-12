using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Core.Playback;

/// <summary>Control operations on the runtime's existing generation and reservation owner.</summary>
public interface IPlaybackControlSessions
{
    PlaybackSession? CaptureCurrent(ulong guildId);
    bool IsCurrent(PlaybackSession session);
    Guid? GetReadyAttemptId(PlaybackSession session);
    PlaybackOccurrence? GetReadyOccurrence(PlaybackSession session);
    bool HasPendingFilterChange(PlaybackSession session);
    ControlReservation ReserveControl(PlaybackSession session, string operationName);
    void ValidateControl(PlaybackSession session, ControlReservation reservation);
    void ReleaseControl(ControlReservation reservation);
    Task<T> RunTransportAsync<T>(PlaybackSession session, Func<Task<T>> transport);
    Task<T> MutateAsync<T>(PlaybackSession session, Func<Task<T>> mutation);
    void RememberConfirmedVolume(PlaybackSession session, float volume);
}
