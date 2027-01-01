using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists;

/// <summary>Reads guild-scoped catalog data and authorizes metadata lookups that start with only a playlist ID.</summary>
public sealed class PlaylistCatalogService(
    IPlaylistRepository playlistRepository,
    IGuildPlaylistTracks guildPlaylistTracks,
    PlaylistAccessService playlistAccessService
)
{
    /// <summary>Checks membership and premium against the stored owner before disclosing playlist metadata.</summary>
    public async Task<PlaylistMetadata?> ResolveMobileAsync(long playlistId, ulong userId, CancellationToken cancellationToken)
    {
        var playlist = await playlistRepository.GetByIdAsync(playlistId, cancellationToken);

        if (playlist is null)
        {
            return null;
        }

        await playlistAccessService.CheckAsync(playlist.GuildId, userId, requireMembership: true, cancellationToken);
        return playlist;
    }

    /// <summary>Finds a playlist by name within a previously authorized guild.</summary>
    public Task<PlaylistMetadata?> FindAsync(ulong guildId, string name, CancellationToken cancellationToken)
    {
        return playlistRepository.GetByGuildAndNameAsync(guildId, name, cancellationToken);
    }

    /// <summary>Restricts the requested track lists to the previously authorized guild.</summary>
    public Task<IReadOnlyList<PlaylistTrack>> ReadTracksAsync(
        ulong guildId,
        IReadOnlyCollection<long> playlistIds,
        CancellationToken cancellationToken
    )
    {
        return guildPlaylistTracks.ReadAsync(guildId, playlistIds, cancellationToken);
    }
}
