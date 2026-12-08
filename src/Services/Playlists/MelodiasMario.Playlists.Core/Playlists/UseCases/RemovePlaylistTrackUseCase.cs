using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists.UseCases;

/// <summary>Removes one one-based position and closes the gap atomically.</summary>
public sealed class RemovePlaylistTrackUseCase(
    IPlaylistRepository playlistRepository,
    IPlaylistTrackRepository playlistTrackRepository)
{
    public async Task<TrackChangeStatus> ExecuteAsync(
        PlaylistReference<PlaylistMutationTarget> request, int trackNumber, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (trackNumber <= 0)
        {
            return TrackChangeStatus.InvalidTrackNumber;
        }

        var (target, error) = await PlaylistMutationLookup.FindAsync(playlistRepository, request, cancellationToken);

        if (target is null)
        {
            return error == PlaylistMutationStatus.InvalidName
                ? TrackChangeStatus.InvalidPlaylistName
                : TrackChangeStatus.PlaylistDoesNotExist;
        }

        return await playlistTrackRepository.RemoveAsync(target, trackNumber, cancellationToken);
    }
}
