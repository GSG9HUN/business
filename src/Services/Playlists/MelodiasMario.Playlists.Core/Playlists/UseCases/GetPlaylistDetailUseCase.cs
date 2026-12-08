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
        PlaylistReference<PlaylistMetadata> request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (request is PlaylistReference<PlaylistMetadata>.Resolved resolved)
        {
            return await ReadAsync(resolved.Value, cancellationToken);
        }

        var (guildId, playlistName) = (PlaylistReference<PlaylistMetadata>.ByName)request;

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

        return await ReadAsync(playlist, cancellationToken);
    }

    private async Task<PlaylistDetailResult> ReadAsync(PlaylistMetadata authorizedPlaylist, CancellationToken cancellationToken)
    {
        var tracks = await _playlistRepository.GetTracksAsync(authorizedPlaylist.Id, cancellationToken);

        return new PlaylistDetailResult(PlaylistDetailStatus.Found, authorizedPlaylist.Name, tracks);
    }
}
