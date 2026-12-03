using MelodiasMario.Application.Playlists.Configuration;
using MelodiasMario.Application.Playlists.Models;
using MelodiasMario.Domain.Playlists;
using MelodiasMario.Interface.Service.Persistence.Exceptions;
using MelodiasMario.Interface.Service.Persistence.Models.Playlists;
using MelodiasMario.Interface.Service.Persistence.Playlists;

namespace MelodiasMario.Application.Playlists;


/// <summary>Coordinates authorized catalog reads and identifier-based playlist metadata and membership changes.</summary>
/// <param name="playlistRepository">Stores playlist metadata and atomic snapshots.</param>
/// <param name="playlistTrackRepository">Stores ordered membership.</param>
/// <param name="options">The configured playlist limits.</param>
public sealed class PlaylistCatalogService(
    IPlaylistRepository playlistRepository,
    IPlaylistTrackRepository playlistTrackRepository,
    PlaylistOptions options
)
{
    private const int MaximumArtworkUriLength = 2048;


    /// <summary>Reads guild metadata and all ordered members with one batched membership query.</summary>
    public async Task<(
        IReadOnlyList<PlaylistSummaryRecord> Playlists,
        IReadOnlyList<PlaylistTrackRecord> Tracks)> ListAsync(
        ulong guildId,
        CancellationToken cancellationToken
    )
    {
        var playlists = await playlistRepository.GetByGuildAsync(guildId, cancellationToken);
        var identifiers = playlists.Select(playlist => playlist.Id)
            .ToList();
        var tracks = await playlistTrackRepository.GetByPlaylistIdsOrderedAsync(identifiers, cancellationToken);

        return (playlists, tracks);
    }

    /// <summary>Reads the ordered members after the host has authorized playlist access.</summary>
    public Task<IReadOnlyList<PlaylistTrackRecord>> GetTracksAsync(long playlistId, CancellationToken cancellationToken)
    {
        return playlistTrackRepository.GetByPlaylistIdOrderedAsync(playlistId, cancellationToken);
    }

    /// <summary>Creates an empty playlist atomically, retaining duplicate-name and limit outcomes.</summary>
    public async Task<PlaylistCatalogMutationResult> CreateAsync(
        ulong guildId,
        string? name,
        CancellationToken cancellationToken
    )
    {
        if (!PlaylistNameValidator.TryNormalize(name, out var normalizedName
        ))
        {
            return new PlaylistCatalogMutationResult(PlaylistCatalogStatus.InvalidName);
        }

        var playlistExists = await playlistRepository.ExistsAsync(guildId, normalizedName, cancellationToken);

        if (playlistExists)
        {
            return new PlaylistCatalogMutationResult(PlaylistCatalogStatus.AlreadyExists, normalizedName);
        }

        try
        {
            var identifier = await playlistRepository.CreateSnapshotAsync(
                guildId,
                normalizedName,
                [],
                options.MaxPlaylistsPerGuild,
                options.MaxTracksPerPlaylist,
                cancellationToken
            );
            var status = identifier is null ? PlaylistCatalogStatus.LimitReached : PlaylistCatalogStatus.Success;

            return new PlaylistCatalogMutationResult(status, normalizedName, identifier);
        }
        catch (UniqueConstraintConflictException)
        {
            return new PlaylistCatalogMutationResult(PlaylistCatalogStatus.AlreadyExists, normalizedName);
        }
    }

    /// <summary>Renames an authorized durable identity without switching to another same-named playlist.</summary>
    public async Task<PlaylistCatalogMutationResult> RenameAsync(
        PlaylistRecord playlist,
        string? newName,
        CancellationToken cancellationToken
    )
    {
        var isPlaylistNameValid = PlaylistNameValidator.TryNormalize(newName, out var normalizedName);

        if (!isPlaylistNameValid)
        {
            return new PlaylistCatalogMutationResult(PlaylistCatalogStatus.InvalidName);
        }

        var playlistExists = await playlistRepository.ExistsAsync(playlist.GuildId, normalizedName, cancellationToken);

        if (playlistExists)
        {
            return new PlaylistCatalogMutationResult(PlaylistCatalogStatus.AlreadyExists, normalizedName);
        }

        try
        {
            var renamed = await playlistRepository.RenameByIdAsync(playlist.Id, normalizedName, cancellationToken);
            var status = renamed ? PlaylistCatalogStatus.Success : PlaylistCatalogStatus.NotFound;

            return new PlaylistCatalogMutationResult(status, normalizedName);
        }
        catch (UniqueConstraintConflictException)
        {
            return new PlaylistCatalogMutationResult(PlaylistCatalogStatus.AlreadyExists, normalizedName);
        }
    }

    /// <summary>Deletes an authorized durable playlist identity.</summary>
    public Task<bool> DeleteAsync(long playlistId, CancellationToken cancellationToken)
    {
        return playlistRepository.DeleteByIdAsync(playlistId, cancellationToken);
    }

    /// <summary>Validates an optional custom cover and updates the authorized playlist identity.</summary>
    public async Task<PlaylistCatalogStatus> SetArtworkAsync(
        long playlistId,
        string? artworkUri,
        CancellationToken cancellationToken
    )
    {
        artworkUri = artworkUri?.Trim();

        if (artworkUri is not null
            && (artworkUri.Length == 0
                || artworkUri.Length > MaximumArtworkUriLength
                || !Uri.TryCreate(artworkUri, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttps
                    && uri.Scheme != Uri.UriSchemeHttp)
                || string.IsNullOrWhiteSpace(uri.Host)
                || !string.IsNullOrEmpty(uri.UserInfo)))
        {
            return PlaylistCatalogStatus.InvalidArtwork;
        }

        var updated = await playlistRepository.SetArtworkAsync(playlistId, artworkUri, cancellationToken);

        return updated ? PlaylistCatalogStatus.Success : PlaylistCatalogStatus.NotFound;
    }

    /// <summary>Validates stored membership before the repository removes and compacts a numbered track.</summary>
    public async Task<PlaylistCatalogStatus> RemoveTrackAsync(
        long playlistId,
        int trackNumber,
        CancellationToken cancellationToken
    )
    {
        if (trackNumber <= 0)
        {
            return PlaylistCatalogStatus.InvalidTrackNumber;
        }

        var tracks = await playlistTrackRepository.GetByPlaylistIdOrderedAsync(playlistId, cancellationToken);

        if (tracks.All(track => track.OrderNumber != trackNumber))
        {
            return PlaylistCatalogStatus.TrackNotFound;
        }

        await playlistTrackRepository.RemoveTrackAsync(playlistId, trackNumber, cancellationToken);

        return PlaylistCatalogStatus.Success;
    }
}
