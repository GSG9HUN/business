using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists;

/// <summary>Commits receipt and playlist together and reads the header and ordered tracks consistently.</summary>
public interface IPlaylistSnapshotRepository
{
    Task<SnapshotResult> CreateAsync(PlaylistSnapshot snapshot, string fingerprint, CancellationToken cancellationToken);

    Task<StoredPlaylist?> ReadAsync(ulong guildId, long? playlistId, string? name, CancellationToken cancellationToken);
}
