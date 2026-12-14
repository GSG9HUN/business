using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;

namespace DC_bot.Service.Music.PlaylistService;

internal sealed class LavalinkPlaylistTrackProvider(OwnerTrackProvider provider) : IPlaylistTrackProvider
{
    public async Task<IReadOnlyList<PlaylistTrackInput>?> LoadAsync(
        string source, bool firstOnly, CancellationToken cancellationToken)
    {
        var tracks = await provider.LoadAsync(source, firstOnly, cancellationToken);
        return tracks?.Select(track => new PlaylistTrackInput(track.Source, track.Identifier, track.Url)).ToArray();
    }
}
