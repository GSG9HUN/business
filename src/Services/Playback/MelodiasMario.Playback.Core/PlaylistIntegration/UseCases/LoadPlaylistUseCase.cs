using System.Collections.Immutable;

namespace MelodiasMario.Playback.Core.PlaylistIntegration.UseCases;

/// <summary>Completes the remote read before Playback joins voice or reserves a session.</summary>
public sealed class LoadPlaylistUseCase(IPlaylistClient playlistClient)
{
    public async Task<OrderedPlaylist?> ExecuteAsync(PlaylistSelection selection, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var byId = selection.PlaylistId is > 0 && selection.Name is null;
        var byName = selection.PlaylistId is null && !string.IsNullOrWhiteSpace(selection.Name);

        if (selection.GuildId == 0 || selection.UserId == 0 || (!byId && !byName))
        {
            return null;
        }

        var playlist = await playlistClient.ReadAsync(selection, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        if (playlist is null || playlist.PlaylistId <= 0 || playlist.GuildId != selection.GuildId
            || (selection.PlaylistId is long id && playlist.PlaylistId != id)
            || (selection.Name is not null && playlist.Name != selection.Name))
        {
            return null;
        }

        if (playlist.Tracks.IsDefault || playlist.Tracks.Any(track => track.OrderNumber <= 0
            || string.IsNullOrWhiteSpace(track.TrackIdentifier))
            || playlist.Tracks.DistinctBy(track => track.OrderNumber).Count() != playlist.Tracks.Length)
        {
            throw new InvalidDataException("Invalid playlist track snapshot.");
        }

        return playlist with
        {
            Tracks = playlist.Tracks.OrderBy(track => track.OrderNumber).ToImmutableArray()
        };
    }
}
