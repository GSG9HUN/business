using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Playback.Models;

namespace MelodiasMario.Playback.Core.Playback;

/// <summary>Confirmation and durable completion use independent deadlines after a possible dispatch.</summary>
public interface ITrackStartRecovery
{
    Task<bool> TryConfirmAsync(TrackStartRequest request, ControlReservation reservation, long itemId, PreparedTrack track);
    Task<bool> CommitAsync(TrackStartRequest request, long itemId, string serializedTrack);
}
