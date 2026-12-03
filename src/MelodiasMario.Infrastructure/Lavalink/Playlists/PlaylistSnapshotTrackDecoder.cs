using Lavalink4NET.Tracks;
using MelodiasMario.Application.Playlists.Models;
using MelodiasMario.Application.Playlists.Ports;

namespace MelodiasMario.Infrastructure.Lavalink.Playlists;


/// <summary>Decodes persisted Lavalink tracks for queue snapshot validation without network access.</summary>
public sealed class PlaylistSnapshotTrackDecoder : IPlaylistSnapshotTrackDecoder
{
    /// <inheritdoc />
    public PlaylistSnapshotTrack? TryDecode(string identifier)
    {
        try
        {
            var track = LavalinkTrack.Parse(identifier, null);
            var durationSeconds = track.Duration <= TimeSpan.Zero
                ? 0
                : track.Duration.TotalSeconds >= int.MaxValue ? int.MaxValue : (int)track.Duration.TotalSeconds;

            return new PlaylistSnapshotTrack(
                track.Uri?.ToString() ?? string.Empty,
                durationSeconds,
                track.ArtworkUri?.ToString()
            );
        }
        catch
        {
            return null;
        }
    }
}
