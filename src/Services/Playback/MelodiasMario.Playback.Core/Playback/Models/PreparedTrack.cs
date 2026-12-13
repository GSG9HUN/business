namespace MelodiasMario.Playback.Core.Playback.Models;

/// <summary>Captured remote identity and one dispatch callback. Preparing a track never starts playback.</summary>
public sealed record PreparedTrack(
    string NodeAddress,
    string NodeSessionId,
    string EncodedTrack,
    string? PreviousEncodedTrack,
    Func<bool> IsCurrent,
    Func<CancellationToken, Task> DispatchAsync);
