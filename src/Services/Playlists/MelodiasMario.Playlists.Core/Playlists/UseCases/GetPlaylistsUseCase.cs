using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists.UseCases;

/// <summary>
/// Lists saved playlists in the owner's stored order.
/// </summary>
public sealed class GetPlaylistsUseCase
{
    private readonly IPlaylistRepository _playlistRepository;

    public GetPlaylistsUseCase(IPlaylistRepository playlistRepository)
    {
        _playlistRepository = playlistRepository;
    }

    public Task<IReadOnlyList<PlaylistSummary>> ExecuteAsync(
        ulong guildId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return _playlistRepository.GetByGuildAsync(guildId, cancellationToken);
    }

    /// <summary>
    /// Reads tracks for an already-authorized list without decoding playback SDK data.
    /// </summary>
    public Task<IReadOnlyList<PlaylistTrack>> GetTracksAsync(
        IReadOnlyCollection<long> playlistIds,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return _playlistRepository.GetTracksForPlaylistsAsync(playlistIds, cancellationToken);
    }
}
