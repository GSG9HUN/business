using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback.Models;

namespace MelodiasMario.Playback.Core.Playback;

/// <summary>Resolves the bound player and prepares one dispatch without making a remote write.</summary>
public interface ITrackStartTransport
{
    bool HasCurrentTrack(PlaybackSession session);
    Task<PreparedTrack> PrepareAsync(PlaybackSession session, string serializedTrack, PlaybackResumeOptions? resume, CancellationToken cancellationToken);
}
