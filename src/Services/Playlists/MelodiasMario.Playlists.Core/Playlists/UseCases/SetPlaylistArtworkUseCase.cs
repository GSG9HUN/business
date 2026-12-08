using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists.UseCases;

/// <summary>Validates an HTTP or HTTPS cover URL. Null restores automatic artwork.</summary>
public sealed class SetPlaylistArtworkUseCase
{
    private readonly IPlaylistRepository _playlistRepository;

    public SetPlaylistArtworkUseCase(IPlaylistRepository playlistRepository)
    {
        _playlistRepository = playlistRepository;
    }

    public async Task<PlaylistMutationStatus> ExecuteAsync(
        PlaylistMutationTarget target,
        string? artworkUri,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedUri = artworkUri?.Trim();

        if (normalizedUri is not null
            && (normalizedUri.Length is 0 or > 2048
                || !Uri.TryCreate(normalizedUri, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
                || string.IsNullOrWhiteSpace(uri.Host)
                || !string.IsNullOrEmpty(uri.UserInfo)))
        {
            return PlaylistMutationStatus.InvalidArtwork;
        }

        var updated = await _playlistRepository.SetArtworkAsync(target, normalizedUri, cancellationToken);

        return updated ? PlaylistMutationStatus.Updated : PlaylistMutationStatus.TargetChanged;
    }
}
