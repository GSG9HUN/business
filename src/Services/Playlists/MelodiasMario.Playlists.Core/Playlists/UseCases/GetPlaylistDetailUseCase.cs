using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists.UseCases;

/// <summary>
/// Resolves a playlist by guild/name or durable ID and reads its ordered contents.
/// The host must authorize the guild before requesting tracks by ID.
/// </summary>
public sealed class GetPlaylistDetailUseCase
{
    private readonly IPlaylistRepository _playlistRepository;

    public GetPlaylistDetailUseCase(IPlaylistRepository playlistRepository)
    {
        _playlistRepository = playlistRepository;
    }

    public async Task<PlaylistDetailResult> ExecuteAsync(
        ulong guildId,
        string? playlistName,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!PlaylistName.TryNormalize(playlistName, out var normalizedName))
        {
            return new PlaylistDetailResult(PlaylistDetailStatus.InvalidName, normalizedName, []);
        }

        var playlist = await _playlistRepository.GetByGuildAndNameAsync(
            guildId,
            normalizedName,
            cancellationToken);

        if (playlist is null)
        {
            return new PlaylistDetailResult(PlaylistDetailStatus.NotFound, normalizedName, []);
        }

        return await ExecuteAsync(playlist, cancellationToken);
    }

    /// <summary>
    /// Resolves metadata so the caller can authorize its owning guild before reading tracks.
    /// </summary>
    public Task<PlaylistMetadata?> FindByIdAsync(long playlistId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return _playlistRepository.GetByIdAsync(playlistId, cancellationToken);
    }

    public async Task<PlaylistDetailResult> ExecuteAsync(
        PlaylistMetadata authorizedPlaylist,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var tracks = await _playlistRepository.GetTracksAsync(authorizedPlaylist.Id, cancellationToken);

        return new PlaylistDetailResult(PlaylistDetailStatus.Found, authorizedPlaylist.Name, tracks);
    }
}
