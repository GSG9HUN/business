using DC_bot.Interface.Service.Music.PlaylistServiceInterface.Models;
using DC_bot.Repositories.Playlists;
using DC_bot.Validation;
using MelodiasMario.Playback.Core.PlaylistIntegration.UseCases;
using MelodiasMario.Playback.Core.PlaylistIntegration;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Microsoft.Extensions.Logging;

namespace DC_bot.Service.Music.PlaylistService;

/// <summary>
/// Reads saved playlists and restores displayable tracks from persisted records.
/// </summary>
/// <param name="loadPlaylistUseCase">Reads the authorized ordered snapshot.</param>
/// <param name="trackDisplayMapper">The track display mapper supplied for this operation.</param>
/// <param name="getPlaylistsUseCase">Reads the owner's guild playlist list.</param>
/// <param name="getPlaylistDetailUseCase">Reads the owner's ordered playlist contents.</param>
/// <param name="logger">The structured logger used at this operation boundary.</param>
internal sealed class PlaylistQueryService(
    LoadPlaylistUseCase loadPlaylistUseCase,
    PlaylistTrackDisplayMapper trackDisplayMapper,
    GetPlaylistsUseCase getPlaylistsUseCase,
    GetPlaylistDetailUseCase getPlaylistDetailUseCase,
    ILogger<PlaylistService> logger)
{

    /// <summary>
    /// Restores a saved playlist&apos;s tracks into a playback-ready load result.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="userId">The authorized actor delegated to the playlist owner.</param>
    /// <param name="playlistName">The playlist name supplied for this operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    internal async Task<LoadPlaylistResult> LoadPlaylistAsync(
        ulong guildId,
        ulong userId,
        string playlistName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            if (!PlaylistNameValidator.TryNormalize(playlistName, out playlistName))
            {
                return new LoadPlaylistResult(LoadPlaylistStatus.InvalidPlaylistName, null);
            }

            var playlist = await loadPlaylistUseCase.ExecuteAsync(
                new PlaylistSelection(guildId, userId, null, playlistName), cancellationToken);

            if (playlist is null)
            {
                logger.LogInformation("Playlist {PlaylistName} was not found for guild {GuildId}", playlistName, guildId);
                return new LoadPlaylistResult(LoadPlaylistStatus.NotFound, null);
            }

            var tracks = playlist.Tracks;

            if (tracks.Length == 0)
            {
                logger.LogInformation("Playlist {PlaylistName} is empty for guild {GuildId}", playlistName, guildId);
                return new LoadPlaylistResult(LoadPlaylistStatus.EmptyPlaylist, null);
            }

            return new LoadPlaylistResult(LoadPlaylistStatus.Loaded, new PlaylistDto(playlist.Name, tracks.Select(track =>
                new PlaylistTrackDto(track.OrderNumber, track.Source, track.TrackIdentifier, track.TrackUri))
                .ToList()));
        }
        catch (OperationCanceledException)when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to load playlist {PlaylistName} for guild {GuildId}", playlistName, guildId);
            return new LoadPlaylistResult(LoadPlaylistStatus.UnknownError, null);
        }
    }

    /// <summary>
    /// Reads the guild&apos;s saved playlists and track counts for a list response.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    internal async Task<ListPlaylistsResult> ListPlaylistsAsync(ulong guildId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var playlists = await getPlaylistsUseCase.ExecuteAsync(guildId, cancellationToken);

            if (playlists.Count == 0)
            {
                logger.LogInformation("No playlists were found for guild {GuildId}", guildId);
                return new ListPlaylistsResult(ListPlaylistsStatus.NoPlaylists, []);
            }

            return new ListPlaylistsResult(ListPlaylistsStatus.Listed, playlists.Select(playlist => new PlaylistSummaryDto(playlist.Name, playlist.TrackCount))
                .ToList());
        }
        catch (OperationCanceledException)when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to list playlists for guild {GuildId}", guildId);
            return new ListPlaylistsResult(ListPlaylistsStatus.UnknownError, []);
        }
    }

    /// <summary>
    /// Reads and restores display metadata for a named guild playlist.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="playlistName">The playlist name supplied for this operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    internal async Task<ViewPlaylistResult> ViewPlaylistAsync(
        ulong guildId,
        string playlistName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var result = await getPlaylistDetailUseCase.ExecuteAsync(new PlaylistReference<PlaylistMetadata>.ByName(guildId, playlistName), cancellationToken);

            if (result.Status == PlaylistDetailStatus.InvalidName)
            {
                return new ViewPlaylistResult(ViewPlaylistStatus.InvalidPlaylistName, result.PlaylistName, []);
            }

            if (result.Status == PlaylistDetailStatus.NotFound)
            {
                logger.LogInformation("Playlist {PlaylistName} was not found for guild {GuildId}", result.PlaylistName, guildId);
                return new ViewPlaylistResult(ViewPlaylistStatus.PlaylistDoesNotExist, result.PlaylistName, []);
            }

            if (result.Tracks.Count == 0)
            {
                logger.LogInformation("Playlist {PlaylistName} is empty for guild {GuildId}", result.PlaylistName, guildId);
                return new ViewPlaylistResult(ViewPlaylistStatus.EmptyPlaylist, result.PlaylistName, []);
            }

            var storedTracks = result.Tracks.Select(LegacyPlaylistRepository.ToLegacyTrack).ToArray();
            var viewTracks = trackDisplayMapper.MapDisplayTracks(storedTracks, result.PlaylistName, guildId);

            if (viewTracks.Count == 0)
            {
                logger.LogWarning("Playlist {PlaylistName} for guild {GuildId} has no displayable tracks", result.PlaylistName, guildId);
                return new ViewPlaylistResult(ViewPlaylistStatus.UnknownError, result.PlaylistName, []);
            }

            return new ViewPlaylistResult(ViewPlaylistStatus.Viewed, result.PlaylistName, viewTracks);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to view playlist {PlaylistName} for guild {GuildId}", playlistName, guildId);
            return new ViewPlaylistResult(ViewPlaylistStatus.UnknownError, playlistName, []);
        }
    }
}
