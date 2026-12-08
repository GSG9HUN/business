using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists.UseCases;

/// <summary>Normalizes playlist names and reports both existing and concurrent guild name conflicts.</summary>
public sealed class RenamePlaylistUseCase
{
    private readonly IPlaylistRepository _playlistRepository;

    public RenamePlaylistUseCase(IPlaylistRepository playlistRepository)
    {
        _playlistRepository = playlistRepository;
    }

    public async Task<PlaylistMutationStatus> ExecuteAsync(
        PlaylistReference<PlaylistMutationTarget> request,
        string? newName,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!PlaylistName.TryNormalize(newName, out var normalizedName))
        {
            return PlaylistMutationStatus.InvalidName;
        }

        var (target, error) = await PlaylistMutationLookup.FindAsync(_playlistRepository, request, cancellationToken);

        if (target is null)
        {
            return error;
        }

        return await RenameAsync(target, normalizedName, cancellationToken);
    }

    private async Task<PlaylistMutationStatus> RenameAsync(
        PlaylistMutationTarget target,
        string normalizedName,
        CancellationToken cancellationToken)
    {
        if (await _playlistRepository.ExistsAsync(target.GuildId, normalizedName, cancellationToken))
        {
            return PlaylistMutationStatus.AlreadyExists;
        }

        return await _playlistRepository.RenameAsync(target, normalizedName, cancellationToken);
    }
}
