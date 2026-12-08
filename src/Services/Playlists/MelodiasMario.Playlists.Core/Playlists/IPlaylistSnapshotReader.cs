using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists;

/// <summary>Reads one consistent, guild-scoped snapshot without requiring write access.</summary>
public interface IPlaylistSnapshotReader
{
    Task<StoredPlaylist?> ReadAsync(ulong guildId, long? playlistId, string? name, CancellationToken cancellationToken);
}
