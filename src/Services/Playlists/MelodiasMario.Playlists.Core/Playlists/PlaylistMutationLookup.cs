using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists;

internal static class PlaylistMutationLookup
{
    internal static async Task<(PlaylistMutationTarget? Target, PlaylistMutationStatus Error)> FindAsync(
        IPlaylistRepository playlistRepository,
        PlaylistReference<PlaylistMutationTarget> request,
        CancellationToken cancellationToken)
    {
        if (request is PlaylistReference<PlaylistMutationTarget>.Resolved resolved)
        {
            return (resolved.Value, default);
        }

        var (guildId, name) = (PlaylistReference<PlaylistMutationTarget>.ByName)request;

        if (!PlaylistName.TryNormalize(name, out var normalizedName))
        {
            return (null, PlaylistMutationStatus.InvalidName);
        }

        var playlist = await playlistRepository.GetByGuildAndNameAsync(guildId, normalizedName, cancellationToken);

        return playlist is null || playlist.GuildId != guildId
            ? (null, PlaylistMutationStatus.NotFound)
            : (new PlaylistMutationTarget(guildId, playlist.Id, normalizedName), default);
    }
}
