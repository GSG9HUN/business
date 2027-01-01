using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists;

/// <summary>Reads the Identity observation for the selected guild and user.</summary>
public interface IPlaylistAccessReader
{
    /// <summary>Returns no grant when Identity cannot find the requested guild.</summary>
    Task<PlaylistAccessGrant?> ReadAsync(ulong guildId, ulong userId, CancellationToken cancellationToken);
}
