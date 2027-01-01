using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists;

/// <summary>Reads an ordered page and its head from the same committed snapshot.</summary>
public interface IPlaylistEventReader
{
    /// <summary>Omitting the cursor returns the head without replaying older events.</summary>
    Task<(long Head, IReadOnlyList<PlaylistChange> Events)> ReadAsync(ulong guildId, long? after, CancellationToken cancellationToken);
}
