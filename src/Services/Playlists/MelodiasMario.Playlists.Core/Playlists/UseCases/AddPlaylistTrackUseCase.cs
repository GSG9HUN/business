using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists.UseCases;

/// <summary>Resolves the playlist once and appends the first provider match.</summary>
public sealed class AddPlaylistTrackUseCase(
    IPlaylistRepository playlistRepository,
    IPlaylistTrackRepository playlistTrackRepository,
    IPlaylistTrackProvider playlistTrackProvider)
{
    public async Task<TrackChangeStatus> ExecuteAsync(
        PlaylistReference<PlaylistMutationTarget> request,
        string source,
        string? commandId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!PlaylistSource.IsValid(source))
        {
            return TrackChangeStatus.InvalidSongUrl;
        }

        var (target, error) = await PlaylistMutationLookup.FindAsync(playlistRepository, request, cancellationToken);

        if (target is null)
        {
            return error == PlaylistMutationStatus.InvalidName
                ? TrackChangeStatus.InvalidPlaylistName
                : TrackChangeStatus.PlaylistDoesNotExist;
        }

        var existing = await playlistTrackRepository.CheckAppendAsync(target, commandId, cancellationToken);

        if (existing is not null)
        {
            return existing.Status;
        }

        var tracks = await playlistTrackProvider.LoadAsync(source.Trim(), firstOnly: true, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        if (tracks is null)
        {
            return TrackChangeStatus.InvalidSongUrl;
        }

        if (tracks.Count == 0)
        {
            return TrackChangeStatus.NoTracksFound;
        }

        var result = await playlistTrackRepository.AppendAsync(target, tracks[0], commandId, cancellationToken);

        return result.Status;
    }
}
