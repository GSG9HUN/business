using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists.UseCases;

/// <summary>
/// Validates and creates a named playlist using the owner's atomic creation operation.
/// </summary>
public sealed class CreatePlaylistUseCase
{
    private readonly IPlaylistRepository _playlistRepository;

    public CreatePlaylistUseCase(IPlaylistRepository playlistRepository)
    {
        _playlistRepository = playlistRepository;
    }

    public async Task<PlaylistCreationResult> ExecuteAsync(
        ulong guildId,
        string? playlistName,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!PlaylistName.TryNormalize(playlistName, out var normalizedName))
        {
            return new PlaylistCreationResult(PlaylistCreationStatus.InvalidName, normalizedName, null);
        }

        if (await _playlistRepository.ExistsAsync(guildId, normalizedName, cancellationToken))
        {
            return new PlaylistCreationResult(PlaylistCreationStatus.AlreadyExists, normalizedName, null);
        }

        return await _playlistRepository.CreateEmptyAsync(guildId, normalizedName, cancellationToken);
    }
}
