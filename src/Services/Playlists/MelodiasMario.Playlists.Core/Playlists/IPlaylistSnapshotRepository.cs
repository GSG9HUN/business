using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists;

/// <summary>Commits receipt and playlist together.</summary>
public interface IPlaylistSnapshotRepository : IPlaylistSnapshotReader
{
    Task<SnapshotResult> CreateAsync(PlaylistSnapshot snapshot, string fingerprint, CancellationToken cancellationToken);
}
