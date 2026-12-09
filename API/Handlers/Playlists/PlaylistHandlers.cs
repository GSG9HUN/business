using System.Text.Json;
using API.Mapping;
using API.Requests.Playlists;
using API.Responses.Playlists;
using DC_bot.BotControl.Payloads;
using DC_bot.BotControl;
using DC_bot.Interface.Service.Persistence.BotControl;
using DC_bot.Interface.Service.Persistence.MobileApps;
using DC_bot.Interface.Service.Persistence.Models.Playlists;
using DC_bot.Repositories.Playlists.Remote;
using DC_bot.Repositories.Playlists;
using DC_bot.Validation;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace API.Handlers.Playlists;

/// <summary>
/// Authorizes playlist reads and edits and queues bot commands for track loading and imports.
/// </summary>
public static class PlaylistHandlers
{

    /// <summary>
    /// Lists authorized guild playlists with track counts and decoded total durations.
    /// </summary>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="mobileAppUserRepository">Reads the authenticated user membership.</param>
    /// <param name="getPlaylistsUseCase">Reads the owner playlist list.</param>
    /// <param name="getPlaylistTracksUseCase">Reads ordered track metadata.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> ListAsync(
        HttpContext httpContext,
        IMobileAppUserRepository mobileAppUserRepository,
        GetPlaylistsUseCase getPlaylistsUseCase,
        GetPlaylistTracksUseCase getPlaylistTracksUseCase,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var (authorizedUserId, accessError) = await ApiUserContext.RequireGuildAccessAsync(
            httpContext, mobileAppUserRepository, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var playlists = await getPlaylistsUseCase.ExecuteAsync(guildId, cancellationToken);
        var playlistIds = playlists.Select(playlist => playlist.Id).ToArray();
        using var delegation = PlaylistDelegation.MobileRequest(authorizedUserId, guildId);
        var storedTracks = await getPlaylistTracksUseCase.ExecuteAsync(playlistIds, cancellationToken);

        var tracksByPlaylistId = storedTracks
            .Select(LegacyPlaylistRepository.ToLegacyTrack)
            .GroupBy(track => track.PlaylistId)
            .ToDictionary(group => group.Key, group => group.ToList());

        var response = new List<PlaylistSummaryResponse>(playlists.Count);

        foreach (var playlist in playlists)
        {
            tracksByPlaylistId.TryGetValue(playlist.Id, out var tracks);

            response.Add(new PlaylistSummaryResponse(
                playlist.Id.ToString(),
                playlist.Name,
                playlist.TrackCount,
                TrackResponseMapper.SumDurations(tracks ?? []),
                playlist.ArtworkUri ?? TrackResponseMapper.FindPlaylistArtworkUri(tracks ?? [])));
        }

        return HttpResults.Ok(response);
    }

    /// <summary>
    /// Returns authorized ordered playlist details, keeping decoding at the HTTP boundary.
    /// </summary>
    public static async Task<IResult> GetAsync(
        long playlistId,
        HttpContext httpContext,
        IMobileAppUserRepository mobileAppUserRepository,
        GetPlaylistMetadataUseCase getPlaylistMetadataUseCase,
        GetPlaylistDetailUseCase getPlaylistDetailUseCase,
        CancellationToken cancellationToken)
    {
        if (playlistId <= 0)
        {
            return HttpResults.BadRequest(new { ErrorMessage = "Invalid playlist id." });
        }

        var playlist = await getPlaylistMetadataUseCase.ExecuteAsync(playlistId, cancellationToken);

        if (playlist is null)
        {
            return HttpResults.NotFound(new { ErrorMessage = "Playlist was not found." });
        }

        var (authorizedUserId, accessError) = await ApiUserContext.RequireGuildAccessAsync(
            httpContext, mobileAppUserRepository, playlist.GuildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        using var delegation = PlaylistDelegation.MobileRequest(authorizedUserId, playlist.GuildId);
        var result = await getPlaylistDetailUseCase.ExecuteAsync(new PlaylistReference<PlaylistMetadata>.Resolved(playlist), cancellationToken);
        var tracks = result.Tracks.Select(LegacyPlaylistRepository.ToLegacyTrack).ToArray();

        return HttpResults.Ok(MapDetail(playlist, tracks));
    }

    /// <summary>
    /// Creates an empty playlist after authorizing the guild, preserving the public conflict responses.
    /// </summary>
    public static async Task<IResult> CreateAsync(
        HttpContext httpContext,
        CreatePlaylistRequest request,
        IMobileAppUserRepository mobileAppUserRepository,
        CreatePlaylistUseCase createPlaylistUseCase,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var (_, accessError) = await ApiUserContext.RequireGuildAccessAsync(
            httpContext, mobileAppUserRepository, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var result = await createPlaylistUseCase.ExecuteAsync(
            guildId,
            request.GetPlaylistName(),
            cancellationToken);

        switch (result.Status)
        {
            case PlaylistCreationStatus.InvalidName:
                return HttpResults.BadRequest(new { ErrorMessage = "Invalid playlist name." });
            case PlaylistCreationStatus.AlreadyExists:
                return HttpResults.Conflict(new { ErrorMessage = $"Playlist '{result.PlaylistName}' already exists." });
            case PlaylistCreationStatus.LimitReached:
                return HttpResults.Conflict(new { ErrorMessage = "Playlist limit reached.", ErrorCode = "PlaylistLimitReached" });
            case PlaylistCreationStatus.Created:
                var playlistId = result.PlaylistId
                    ?? throw new InvalidOperationException("Created playlist did not return an ID.");

                return HttpResults.Created(
                    $"/api/playlists/{playlistId}",
                    new PlaylistSummaryResponse(playlistId.ToString(), result.PlaylistName, 0, 0));
            default:
                throw new ArgumentOutOfRangeException(nameof(result.Status));
        }
    }

    /// <summary>
    /// Sets or clears the custom cover of an authorized playlist.
    /// </summary>
    /// <param name="playlistId">The playlist id value for this operation.</param>
    /// <param name="request">The client request to validate and process.</param>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="userRepository">Reads the authenticated user membership.</param>
    /// <param name="getPlaylistMetadataUseCase">Reads owner metadata before the guild access check.</param>
    /// <param name="setPlaylistArtworkUseCase">Applies the authorized catalog change.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> SetArtworkAsync(
        long playlistId,
        SetPlaylistArtworkRequest request,
        HttpContext httpContext,
        IMobileAppUserRepository userRepository,
        GetPlaylistMetadataUseCase getPlaylistMetadataUseCase,
        SetPlaylistArtworkUseCase setPlaylistArtworkUseCase,
        CancellationToken cancellationToken)
    {
        var (playlist, accessError) = await RequirePlaylistAccessAsync(
            playlistId,
            httpContext,
            userRepository,
            getPlaylistMetadataUseCase,
            cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var target = new PlaylistMutationTarget(playlist!.GuildId, playlist.Id);
        var status = await setPlaylistArtworkUseCase.ExecuteAsync(target, request.ArtworkUri, cancellationToken);

        return status switch
        {
            PlaylistMutationStatus.Updated => HttpResults.NoContent(),
            PlaylistMutationStatus.InvalidArtwork => HttpResults.BadRequest(new
            {
                ErrorMessage = "Artwork must be an absolute HTTP or HTTPS URL of at most 2048 characters, or null."
            }),
            PlaylistMutationStatus.TargetChanged => HttpResults.NotFound(new { ErrorMessage = "Playlist was not found." }),
            _ => throw new ArgumentOutOfRangeException(nameof(status))
        };
    }

    /// <summary>Renames an authorized playlist after validating its name and checking guild name uniqueness.</summary>
    public static async Task<IResult> RenameAsync(
        long playlistId,
        RenamePlaylistRequest request,
        HttpContext httpContext,
        IMobileAppUserRepository userRepository,
        GetPlaylistMetadataUseCase getPlaylistMetadataUseCase,
        RenamePlaylistUseCase renamePlaylistUseCase,
        CancellationToken cancellationToken)
    {
        var (playlist, accessError) = await RequirePlaylistAccessAsync(playlistId, httpContext, userRepository, getPlaylistMetadataUseCase, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var target = new PlaylistMutationTarget(playlist!.GuildId, playlist.Id);
        var status = await renamePlaylistUseCase.ExecuteAsync(new PlaylistReference<PlaylistMutationTarget>.Resolved(target), request.NewName, cancellationToken);

        return status switch
        {
            PlaylistMutationStatus.Updated => HttpResults.NoContent(),
            PlaylistMutationStatus.InvalidName => HttpResults.BadRequest(new { ErrorMessage = "Invalid playlist name." }),
            PlaylistMutationStatus.AlreadyExists => HttpResults.Conflict(new { ErrorMessage = $"Playlist '{request.NewName?.Trim()}' already exists." }),
            PlaylistMutationStatus.TargetChanged => HttpResults.NotFound(new { ErrorMessage = "Playlist was not found." }),
            _ => throw new ArgumentOutOfRangeException(nameof(status))
        };
    }

    /// <summary>
    /// Deletes a playlist only after confirming guild access.
    /// </summary>
    /// <param name="playlistId">The playlist id value for this operation.</param>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="userRepository">Reads the authenticated user membership.</param>
    /// <param name="getPlaylistMetadataUseCase">Reads owner metadata before the guild access check.</param>
    /// <param name="deletePlaylistUseCase">Applies the authorized catalog change.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> DeleteAsync(
        long playlistId,
        HttpContext httpContext,
        IMobileAppUserRepository userRepository,
        GetPlaylistMetadataUseCase getPlaylistMetadataUseCase,
        DeletePlaylistUseCase deletePlaylistUseCase,
        CancellationToken cancellationToken)
    {
        var (playlist, accessError) = await RequirePlaylistAccessAsync(playlistId, httpContext, userRepository, getPlaylistMetadataUseCase, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var target = new PlaylistMutationTarget(playlist!.GuildId, playlist.Id);
        var status = await deletePlaylistUseCase.ExecuteAsync(new PlaylistReference<PlaylistMutationTarget>.Resolved(target), cancellationToken);

        return status switch
        {
            PlaylistMutationStatus.Updated => HttpResults.NoContent(),
            PlaylistMutationStatus.TargetChanged => HttpResults.NotFound(new { ErrorMessage = "Playlist was not found." }),
            _ => throw new ArgumentOutOfRangeException(nameof(status))
        };
    }

    /// <summary>
    /// Removes an existing ordered playlist track after validating access and track number.
    /// </summary>
    /// <param name="playlistId">The playlist id value for this operation.</param>
    /// <param name="trackNumber">The track number value for this operation.</param>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="userRepository">Reads the authenticated user membership.</param>
    /// <param name="getPlaylistMetadataUseCase">Reads owner metadata before the guild access check.</param>
    /// <param name="removePlaylistTrackUseCase">Removes an ordered track from the authorized playlist.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> RemoveTrackAsync(
        long playlistId,
        int trackNumber,
        HttpContext httpContext,
        IMobileAppUserRepository userRepository,
        GetPlaylistMetadataUseCase getPlaylistMetadataUseCase,
        RemovePlaylistTrackUseCase removePlaylistTrackUseCase,
        CancellationToken cancellationToken)
    {
        var(playlist, accessError) = await RequirePlaylistAccessAsync(playlistId, httpContext, userRepository, getPlaylistMetadataUseCase, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var target = new PlaylistMutationTarget(playlist!.GuildId, playlist.Id);
        var status = await removePlaylistTrackUseCase.ExecuteAsync(
            new PlaylistReference<PlaylistMutationTarget>.Resolved(target), trackNumber, cancellationToken);

        if (status == TrackChangeStatus.InvalidTrackNumber)
        {
            return HttpResults.BadRequest(new { ErrorMessage = "Invalid track number." });
        }

        if (status != TrackChangeStatus.Removed)
        {
            return HttpResults.NotFound(new { ErrorMessage = "Playlist track was not found." });
        }

        return HttpResults.NoContent();
    }

    /// <summary>
    /// Queues a durable bot command to resolve and add a supplied track URL to an authorized playlist.
    /// </summary>
    /// <param name="playlistId">The playlist id value for this operation.</param>
    /// <param name="request">The client request to validate and process.</param>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="userRepository">Reads the authenticated user membership.</param>
    /// <param name="getPlaylistMetadataUseCase">Reads owner metadata before the guild access check.</param>
    /// <param name="commandsRepository">Reads owner metadata before the guild access check.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> AddTrackAsync(
        long playlistId,
        AddSongRequest request,
        HttpContext httpContext,
        IMobileAppUserRepository userRepository,
        GetPlaylistMetadataUseCase getPlaylistMetadataUseCase,
        IBotControlCommandsRepository commandsRepository,
        CancellationToken cancellationToken)
    {
        var(playlist, accessError) = await RequirePlaylistAccessAsync(playlistId, httpContext, userRepository, getPlaylistMetadataUseCase, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        if (!PlaylistSource.IsValid(request.SongUrl))
        {
            return HttpResults.BadRequest(new { ErrorMessage = "Song URL is required." });
        }

        var discordUserId = ApiUserContext.TryGetDiscordUserId(httpContext, out var userId) ? userId : 0;
        var payloadJson = JsonSerializer.Serialize(new PlaylistTrackCommandPayload(playlist!.Id.ToString(), playlist.Name, request.SongUrl.Trim()));
        var command = await commandsRepository.EnqueueAsync(playlist.GuildId, discordUserId, BotControlCommandTypes.AddSong, payloadJson, cancellationToken);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    /// <summary>
    /// Queues a durable bot command to load an authorized playlist into playback.
    /// </summary>
    /// <param name="playlistId">The playlist id value for this operation.</param>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="userRepository">Reads the authenticated user membership.</param>
    /// <param name="getPlaylistMetadataUseCase">Reads owner metadata before the guild access check.</param>
    /// <param name="commandsRepository">Reads owner metadata before the guild access check.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> LoadAsync(
        long playlistId,
        HttpContext httpContext,
        IMobileAppUserRepository userRepository,
        GetPlaylistMetadataUseCase getPlaylistMetadataUseCase,
        IBotControlCommandsRepository commandsRepository,
        CancellationToken cancellationToken)
    {
        var(playlist, accessError) = await RequirePlaylistAccessAsync(playlistId, httpContext, userRepository, getPlaylistMetadataUseCase, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var discordUserId = ApiUserContext.TryGetDiscordUserId(httpContext, out var userId) ? userId : 0;
        var payloadJson = JsonSerializer.Serialize(new PlaylistCommandPayload(playlist!.Id.ToString(), playlist.Name));
        var command = await commandsRepository.EnqueueAsync(playlist.GuildId, discordUserId, BotControlCommandTypes.LoadPlaylist, payloadJson, cancellationToken);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    /// <summary>
    /// Validates a playlist import request and queues a durable bot command to resolve its URL.
    /// </summary>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="request">The client request to validate and process.</param>
    /// <param name="userRepository">Reads the authenticated user membership.</param>
    /// <param name="commandsRepository">Reads owner metadata before the guild access check.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> ImportAsync(
        HttpContext httpContext,
        ImportPlaylistRequest request,
        IMobileAppUserRepository userRepository,
        IBotControlCommandsRepository commandsRepository,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var(discordUserId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, userRepository, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        if (
            !PlaylistNameValidator.TryNormalize(
            request.Name,
            out var playlistName))
        {
            return HttpResults.BadRequest(new { ErrorMessage = "Invalid playlist name." });
        }

        if (!PlaylistSource.IsValid(request.Url))
        {
            return HttpResults.BadRequest(new { ErrorMessage = "Playlist URL is required." });
        }

        var payloadJson = JsonSerializer.Serialize(new PlaylistImportCommandPayload(playlistName, request.Url.Trim()));
        var command = await commandsRepository.EnqueueAsync(guildId, discordUserId, BotControlCommandTypes.ImportPlaylist, payloadJson, cancellationToken);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    /// <summary>
    /// Loads a valid playlist and checks the authenticated user&apos;s access to its guild.
    /// </summary>
    /// <param name="playlistId">The playlist id value for this operation.</param>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="userRepository">Reads the authenticated user membership.</param>
    /// <param name="getPlaylistMetadataUseCase">Reads owner metadata before the guild access check.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    private static async Task<(PlaylistMetadata? Playlist, IResult? Error)> RequirePlaylistAccessAsync(
        long playlistId,
        HttpContext httpContext,
        IMobileAppUserRepository userRepository,
        GetPlaylistMetadataUseCase getPlaylistMetadataUseCase,
        CancellationToken cancellationToken)
    {
        if (playlistId <= 0)
        {
            return (null, HttpResults.BadRequest(new { ErrorMessage = "Invalid playlist id." }));
        }

        var playlist = await getPlaylistMetadataUseCase.ExecuteAsync(playlistId, cancellationToken);

        if (playlist is null)
        {
            return (null, HttpResults.NotFound(new { ErrorMessage = "Playlist was not found." }));
        }

        var(_, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, userRepository, playlist.GuildId, cancellationToken);
        return accessError is null ? (playlist, null) : (null, accessError);
    }

    /// <summary>
    /// Builds playlist detail from decodable tracks while preserving the stored track count and total duration.
    /// </summary>
    /// <param name="playlist">The playlist value for this operation.</param>
    /// <param name="tracks">The tracks value for this operation.</param>
    /// <returns>The computed map detail result.</returns>
    private static PlaylistDetailResponse MapDetail(PlaylistMetadata playlist, IReadOnlyList<PlaylistTrackRecord> tracks)
    {
        var responseTracks = tracks.Select(TrackResponseMapper.TryMapPlaylistTrack)
            .Where(track => track is not null)
            .Cast<PlaylistTrackResponse>()
            .ToList();

        return new PlaylistDetailResponse(
            playlist.Id.ToString(),
            playlist.GuildId.ToString(),
            playlist.Name,
            tracks.Count,
            TrackResponseMapper.SumDurations(tracks),
            responseTracks,
            playlist.ArtworkUri ?? TrackResponseMapper.FindPlaylistArtworkUri(tracks));
    }
}
