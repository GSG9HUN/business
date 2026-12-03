using MelodiasMario.Application.Playlists.Configuration;
using MelodiasMario.Application.Playlists.Ports;
using MelodiasMario.Domain.Playlists;
using MelodiasMario.Interface.Service.Music.PlaylistServiceInterface.Models;
using MelodiasMario.Interface.Service.Persistence.Exceptions;
using MelodiasMario.Interface.Service.Persistence.Guilds;
using MelodiasMario.Interface.Service.Persistence.Playlists;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Service.Music.PlaylistService;


/// <summary>
/// Loads and edits playlist tracks while enforcing configured playlist limits.
/// </summary>
/// <param name="playlistRepository">The playlist repository dependency used by this boundary.</param>
/// <param name="playlistTrackRepository">The playlist track repository dependency used by this boundary.</param>
/// <param name="trackProvider">Resolves and encodes source tracks without exposing provider SDK types.</param>
/// <param name="options">The options supplied for this operation.</param>
/// <param name="guildDataRepository">Checks active guild premium entitlement.</param>
/// <param name="logger">The structured logger used at this operation boundary.</param>
public sealed class PlaylistTrackMutationService(
    IPlaylistRepository playlistRepository,
    IPlaylistTrackRepository playlistTrackRepository,
    IPlaylistTrackProvider trackProvider,
    PlaylistOptions options,
    ILogger logger,
    IGuildDataRepository guildDataRepository
)
{
    private const int MinimumConfiguredLimit = 1;
    private const string ImportTrackLoadOperation = "SavePlaylistAsync.LoadTracksAsync";
    private const string AddTrackLoadOperation = "AddSongToPlaylistAsync.LoadTracksAsync";


    /// <summary>
    /// Loads source tracks into a saved playlist while enforcing names, ownership, and configured limits.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="playlistName">The playlist name supplied for this operation.</param>
    /// <param name="playlistUrl">The playlist url supplied for this operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public async Task<ImportPlaylistResult> ImportPlaylistAsync(
        ulong guildId,
        string playlistName,
        string playlistUrl,
        CancellationToken cancellationToken = default
    )
    {
        return (await ImportPlaylistWithCountAsync(guildId, playlistName, playlistUrl, cancellationToken)).Status;
    }

    /// <summary>Imports once and reports the count from the saved snapshot without a second database read.</summary>
    public async Task<(
        ImportPlaylistResult Status,
        int SavedCount)> ImportPlaylistWithCountAsync(
        ulong guildId,
        string playlistName,
        string playlistUrl,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var isPlaylistNameValid = PlaylistNameValidator.TryNormalize(playlistName, out playlistName);

        if (!isPlaylistNameValid)
        {
            logger.LogWarning("Invalid SavePlaylist request. GuildId: {GuildId}, PlaylistName: {PlaylistName}", guildId, playlistName);

            return (ImportPlaylistResult.InvalidPlaylistName, 0);
        }

        playlistUrl = playlistUrl.Trim();

        if (string.IsNullOrWhiteSpace(playlistUrl
        ))
        {
            logger.LogWarning(
                "Invalid SavePlaylist URL. GuildId: {GuildId}, PlaylistName: {PlaylistName}, PlaylistUrl: {PlaylistUrl}",
                guildId,
                playlistName,
                playlistUrl
            );

            return (ImportPlaylistResult.UnknownError, 0);
        }

        try
        {
            logger.LogInformation("Saving playlist {PlaylistName} for guild {GuildId}", playlistName, guildId);
            var exists = await playlistRepository.ExistsAsync(guildId, playlistName, cancellationToken: cancellationToken);

            if (exists)
            {
                logger.LogWarning("Playlist {PlaylistName} already exists for guild {GuildId}", playlistName, guildId);

                return (ImportPlaylistResult.AlreadyExists, 0);
            }

            if (await IsPlaylistLimitReachedAsync(guildId, cancellationToken))
            {
                var maxPlaylists = Math.Max(MinimumConfiguredLimit, options.MaxPlaylistsPerGuild);
                logger.LogWarning(
                    "Playlist limit reached for guild {GuildId}. MaxPlaylistsPerGuild: {MaxPlaylistsPerGuild}",
                    guildId,
                    maxPlaylists
                );

                return (ImportPlaylistResult.PlaylistLimitReached, 0);
            }

            var loadResult = await trackProvider.LoadTracksAsync(
                playlistUrl,
                ImportTrackLoadOperation,
                cancellationToken
            );
            var tracks = loadResult.Tracks;

            if (loadResult.IsFailed || tracks.Count == 0)
            {
                logger.LogWarning(
                    "No tracks found for playlist {PlaylistName} with URL {PlaylistUrl} for guild {GuildId}",
                    playlistName,
                    playlistUrl,
                    guildId
                );

                return (ImportPlaylistResult.NoTracksFound, 0);
            }

            var maxImportedTracks = GetMaxImportedTracks();
            var trackLimit = GetMaxTracksPerPlaylist();

            if ((tracks.Count > maxImportedTracks || tracks.Count > trackLimit)
                && !await guildDataRepository.IsPremiumAsync(guildId, cancellationToken))
            {
                logger.LogWarning(
                    "Playlist {PlaylistName} for guild {GuildId} has {TrackCount} tracks, exceeding limits. MaxImportedTracks: {MaxImportedTracks}, MaxTracksPerPlaylist: {MaxTracksPerPlaylist}",
                    playlistName,
                    guildId,
                    tracks.Count,
                    maxImportedTracks,
                    trackLimit
                );

                return (ImportPlaylistResult.TrackLimitExceeded, 0);
            }

            var trackRecords = tracks;
            var playlistId = await playlistRepository.CreateSnapshotAsync(
                guildId,
                playlistName,
                trackRecords,
                options.MaxPlaylistsPerGuild,
                trackLimit,
                cancellationToken
            );

            if (playlistId is null)
            {
                return (ImportPlaylistResult.PlaylistLimitReached, 0);
            }

            logger.LogInformation(
                "Saved playlist {PlaylistName} for guild {GuildId}. Track count: {TrackCount}",
                playlistName,
                guildId,
                trackRecords.Count
            );

            return (ImportPlaylistResult.Saved, trackRecords.Count);
        }
        catch (UniqueConstraintConflictException ex)
        {
            logger.LogWarning(ex, "Playlist {PlaylistName} already exists for guild {GuildId}", playlistName, guildId);

            return (ImportPlaylistResult.AlreadyExists, 0);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to save playlist {PlaylistName} for guild {GuildId}", playlistName, guildId);

            return (ImportPlaylistResult.UnknownError, 0);
        }
    }

    /// <summary>
    /// Loads a source track and appends it when playlist naming and track limits permit it.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="playlistName">The playlist name supplied for this operation.</param>
    /// <param name="songUrl">The song url supplied for this operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public async Task<AddSongResult> AddSongToPlaylistAsync(
        ulong guildId,
        string playlistName,
        string songUrl,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var isPlaylistNameValid = PlaylistNameValidator.TryNormalize(playlistName, out playlistName);

        if (!isPlaylistNameValid)
        {
            logger.LogWarning("Invalid AddSongToPlaylist request. GuildId: {GuildId}, PlaylistName: {PlaylistName}", guildId, playlistName);

            return AddSongResult.InvalidPlaylistName;
        }

        songUrl = songUrl.Trim();

        if (string.IsNullOrWhiteSpace(songUrl))
        {
            return AddSongResult.InvalidSongUrl;
        }

        try
        {
            var playlist = await playlistRepository.GetByGuildAndNameAsync(guildId, playlistName, cancellationToken);

            if (playlist is null)
            {
                logger.LogInformation("Playlist {PlaylistName} was not found for guild {GuildId}", playlistName, guildId);

                return AddSongResult.PlaylistDoesNotExist;
            }

            var existingTracks = await playlistTrackRepository.GetByPlaylistIdOrderedAsync(playlist.Id, cancellationToken);

            if (existingTracks.Count >= GetMaxTracksPerPlaylist()
                && !await guildDataRepository.IsPremiumAsync(guildId, cancellationToken))
            {
                logger.LogWarning(
                    "Playlist {PlaylistName} in guild {GuildId} has reached the track limit {TrackLimit}",
                    playlistName,
                    guildId,
                    options.MaxTracksPerPlaylist
                );

                return AddSongResult.TrackLimitReached;
            }

            var loadedTrack = await trackProvider.LoadTracksAsync(
                songUrl,
                AddTrackLoadOperation,
                cancellationToken
            );

            if (loadedTrack.IsFailed)
            {
                return AddSongResult.InvalidSongUrl;
            }

            var tracks = loadedTrack.Tracks;

            if (tracks.Count == 0)
            {
                return AddSongResult.NoTracksFound;
            }

            await playlistTrackRepository.AddTrackAsync(playlist.Id, tracks[0], cancellationToken);

            return AddSongResult.Added;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to add song to the playlist {PlaylistName} for the guild {GuildId}", playlistName, guildId);

            return AddSongResult.UnknownError;
        }
    }

    /// <summary>
    /// Removes a numbered track from a guild-owned saved playlist.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="playlistName">The playlist name supplied for this operation.</param>
    /// <param name="trackNumber">The track number supplied for this operation.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    public async Task<RemoveSongResult> RemoveSongFromPlaylistAsync(
        ulong guildId,
        string playlistName,
        int trackNumber,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var isPlaylistNameValid = PlaylistNameValidator.TryNormalize(playlistName, out playlistName);

        if (!isPlaylistNameValid)
        {
            return RemoveSongResult.InvalidPlaylistName;
        }

        if (trackNumber <= 0)
        {
            return RemoveSongResult.InvalidTrackNumber;
        }

        try
        {
            var playlist = await playlistRepository.GetByGuildAndNameAsync(guildId, playlistName, cancellationToken: cancellationToken);

            if (playlist is null)
            {
                logger.LogInformation("Playlist {PlaylistName} was not found for guild {GuildId}", playlistName, guildId);

                return RemoveSongResult.PlaylistDoesNotExist;
            }

            var tracks = await playlistTrackRepository.GetByPlaylistIdOrderedAsync(playlist.Id, cancellationToken: cancellationToken);

            if (tracks.All(track => track.OrderNumber != trackNumber))
            {
                logger.LogInformation(
                    "Track number {TrackNumber} was not found in playlist {PlaylistName} for guild {GuildId}",
                    trackNumber,
                    playlistName,
                    guildId
                );

                return RemoveSongResult.SongNotFound;
            }

            await playlistTrackRepository.RemoveTrackAsync(playlist.Id, trackNumber, cancellationToken: cancellationToken);
            logger.LogInformation(
                "Removed track number {TrackNumber} from playlist {PlaylistName} for guild {GuildId}",
                trackNumber,
                playlistName,
                guildId
            );

            return RemoveSongResult.Removed;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Failed to remove track number {TrackNumber} from playlist {PlaylistName} for guild {GuildId}",
                trackNumber,
                playlistName,
                guildId
            );

            return RemoveSongResult.UnknownError;
        }
    }

    /// <summary>
    /// Checks the guild&apos;s playlist count against the configured limit.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>A task yielding whether the requested check or operation succeeded.</returns>
    private async Task<bool> IsPlaylistLimitReachedAsync(ulong guildId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var isPremium = await guildDataRepository.IsPremiumAsync(guildId, cancellationToken);

        if (isPremium)
        {
            return false;
        }

        var maxPlaylists = Math.Max(MinimumConfiguredLimit, options.MaxPlaylistsPerGuild);
        var playlists = await playlistRepository.GetByGuildAsync(guildId, cancellationToken: cancellationToken);

        return playlists.Count >= maxPlaylists;
    }

    /// <summary>
    /// Returns the configured saved-playlist track limit.
    /// </summary>
    /// <returns>The value produced for the supplied operation context.</returns>
    private int GetMaxTracksPerPlaylist()
    {
        return Math.Max(MinimumConfiguredLimit, options.MaxTracksPerPlaylist);
    }

    /// <summary>
    /// Returns the configured cap on imported source tracks.
    /// </summary>
    /// <returns>The value produced for the supplied operation context.</returns>
    private int GetMaxImportedTracks()
    {
        return Math.Max(MinimumConfiguredLimit, options.MaxImportedTracks);
    }
}
