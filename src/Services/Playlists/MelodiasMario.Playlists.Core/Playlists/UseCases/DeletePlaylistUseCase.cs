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
        ulong guildId,
        string? currentName,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!PlaylistName.TryNormalize(currentName, out var normalizedName))
        {
            return PlaylistMutationStatus.InvalidName;
        }

        var target = await PlaylistMutationLookup.FindAsync(_playlistRepository, guildId, normalizedName, cancellationToken);

        if (target is null)
        {
            return PlaylistMutationStatus.NotFound;
        }

        return await ExecuteAsync(target, cancellationToken);
    }

    public async Task<PlaylistMutationStatus> ExecuteAsync(
        PlaylistMutationTarget target,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var deleted = await _playlistRepository.DeleteAsync(target, cancellationToken);

        return deleted ? PlaylistMutationStatus.Updated : PlaylistMutationStatus.TargetChanged;
    }
}
