using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists.UseCases;

/// <summary>Deletes an authorized playlist by ID or by its guild-scoped Discord name.</summary>
public sealed class DeletePlaylistUseCase
{
    private readonly IPlaylistRepository _playlistRepository;

    public DeletePlaylistUseCase(IPlaylistRepository playlistRepository)
    {
        _playlistRepository = playlistRepository;
    }

    public async Task<PlaylistMutationStatus> ExecuteAsync(
        PlaylistReference<PlaylistMutationTarget> request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (target, error) = await PlaylistMutationLookup.FindAsync(_playlistRepository, request, cancellationToken);

        if (target is null)
        {
            return error;
        }

        var deleted = await _playlistRepository.DeleteAsync(target, cancellationToken);

        return deleted ? PlaylistMutationStatus.Updated : PlaylistMutationStatus.TargetChanged;
    }
}
