using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists.UseCases;

public sealed class GetPlaylistMetadataUseCase
{
    private readonly IPlaylistRepository _playlistRepository;

    public GetPlaylistMetadataUseCase(IPlaylistRepository playlistRepository)
    {
        _playlistRepository = playlistRepository;
    }

    /// <summary>
    /// Resolves metadata so the caller can authorize its owning guild before reading tracks.
    /// </summary>
    public Task<PlaylistMetadata?> ExecuteAsync(long playlistId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return _playlistRepository.GetByIdAsync(playlistId, cancellationToken);
    }
}
