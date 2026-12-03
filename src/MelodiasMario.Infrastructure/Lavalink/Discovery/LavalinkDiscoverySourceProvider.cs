using Lavalink4NET;
using Lavalink4NET.Rest.Entities.Tracks;
using Lavalink4NET.Tracks;

namespace MelodiasMario.Infrastructure.Lavalink.Discovery;

/// <summary>Adapts source loading for host-selected Discovery seeds without accepting playlist loads as single tracks.</summary>
/// <param name="audio">The existing configured Lavalink audio service.</param>
public sealed class LavalinkDiscoverySourceProvider(IAudioService audio)
{
    /// <summary>Loads the host query with its already resolved search mode and preserves SDK/provider failures.</summary>
    public async Task<LavalinkTrack?> LoadSingleAsync(
        string query,
        TrackSearchMode searchMode,
        CancellationToken cancellationToken
    )
    {
        var loaded = await audio.Tracks.LoadTracksAsync(query, searchMode, cancellationToken: cancellationToken);
        return loaded.IsPlaylist ? null : loaded.Track;
    }
}
