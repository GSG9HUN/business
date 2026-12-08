using DC_bot.Interface.Service.Music.Search;
using DC_bot.Interface.Service.Music.Tracks;
using DC_bot.Wrapper.Lavalink;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;

namespace DC_bot.Service.Music.PlaylistService;

internal sealed class LavalinkPlaylistTrackProvider(
    ITrackSearchResolverService trackSearchResolverService,
    ITrackSerializer trackSerializer,
    PlaylistTrackLoader playlistTrackLoader) : IPlaylistTrackProvider
{
    public async Task<IReadOnlyList<PlaylistTrackInput>?> LoadAsync(
        string source, bool firstOnly, CancellationToken cancellationToken)
    {
        var mode = trackSearchResolverService.ResolveSearchMode(source);
        var result = await playlistTrackLoader.LoadTracksAsync(source, mode, nameof(LoadAsync), cancellationToken);

        if (result.IsFailed)
        {
            return null;
        }

        var tracks = result.Tracks.ToList();

        if (tracks.Count == 0 && result.Track is not null)
        {
            tracks.Add(result.Track);
        }

        var inputs = new List<PlaylistTrackInput>();

        foreach (var track in tracks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var identifier = trackSerializer.Serialize(new LavaLinkTrackWrapper(track));
            if (string.IsNullOrWhiteSpace(identifier))
            {
                return null;
            }

            inputs.Add(new PlaylistTrackInput(mode.ToString(), identifier, track.Uri?.ToString() ?? string.Empty));

            if (firstOnly)
            {
                break;
            }
        }

        return inputs;
    }
}
