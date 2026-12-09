using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists;

/// <summary>Filter every requested ID by its owning guild at the storage boundary.</summary>
public interface IGuildPlaylistTracks
{
    Task<IReadOnlyList<PlaylistTrack>> ReadAsync(ulong guildId, IReadOnlyCollection<long> ids, CancellationToken cancellationToken);
}
