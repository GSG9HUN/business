using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists.UseCases;

public sealed class GetPlaylistTracksUseCase
{
    private readonly IPlaylistRepository _playlistRepository;

    public GetPlaylistTracksUseCase(IPlaylistRepository playlistRepository)
    {
        _playlistRepository = playlistRepository;
    }

    /// <summary>
    /// Reads tracks for an already-authorized list without decoding playback SDK data.
    /// </summary>
    public Task<IReadOnlyList<PlaylistTrack>> ExecuteAsync(
        IReadOnlyCollection<long> playlistIds,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return _playlistRepository.GetTracksForPlaylistsAsync(playlistIds, cancellationToken);
    }
}
