using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists;

internal static class PlaylistMutationLookup
{
    internal static async Task<PlaylistMutationTarget?> FindAsync(
        IPlaylistRepository playlistRepository,
        ulong guildId,
        string normalizedName,
        CancellationToken cancellationToken)
    {
        var playlist = await playlistRepository.GetByGuildAndNameAsync(guildId, normalizedName, cancellationToken);

        return playlist is null || playlist.GuildId != guildId
            ? null
            : new PlaylistMutationTarget(guildId, playlist.Id, normalizedName);
    }
}
