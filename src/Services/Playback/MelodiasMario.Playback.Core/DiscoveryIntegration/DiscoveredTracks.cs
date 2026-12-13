namespace MelodiasMario.Playback.Core.DiscoveryIntegration;

public sealed record DiscoveredTracks(bool IsPlaylist, IReadOnlyList<string> Tracks);
