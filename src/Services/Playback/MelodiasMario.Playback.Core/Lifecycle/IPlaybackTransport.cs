using MelodiasMario.Playback.Core.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Core.Lifecycle;

/// <summary>Synchronous player lookups used under the guild lock. Implementations must not perform I/O.</summary>
public interface IPlaybackTransport
{
    string? GetCurrentTrack(PlayerHandle handle);
    bool MatchesTrackIdentity(string? expectedEncoded, string receivedEncoded);
    void Release(PlayerHandle handle);
}
