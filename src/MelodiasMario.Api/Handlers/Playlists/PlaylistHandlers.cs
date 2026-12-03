using System.Text.Json;
using API.Mapping;
using API.Requests.Playlists;
using API.Responses.Playlists;
using HttpResults = Microsoft.AspNetCore.Http.Results;
using MelodiasMario.Application.Playlists;
using MelodiasMario.Application.Playlists.Models;
using MelodiasMario.BotControl;
using MelodiasMario.BotControl.Payloads;
using MelodiasMario.Domain.Playlists;
using MelodiasMario.Interface.Service.Persistence.BotControl;
using MelodiasMario.Interface.Service.Persistence.MobileApps;
using MelodiasMario.Interface.Service.Persistence.Models.Playlists;
using MelodiasMario.Interface.Service.Persistence.Playlists;

namespace API.Handlers.Playlists;


/// <summary>
/// Authorizes playlist reads and edits and queues bot commands for track loading and imports.
/// </summary>
public static class PlaylistHandlers
{
    private const string GuildRouteItemKey = "guildId";
    private const string PlaylistLimitReachedErrorCode = "PlaylistLimitReached";


    /// <summary>
    /// Lists authorized guild playlists with track counts and decoded total durations.
    /// </summary>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="userRepository">The injected persistence contract used by this operation.</param>
    /// <param name="playlistCatalogService">Coordinates authorized playlist catalog operations.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> ListAsync(
        HttpContext httpContext,
        IMobileAppUserRepository userRepository,
        PlaylistCatalogService playlistCatalogService,
        CancellationToken cancellationToken
    )
    {
        var guildId = (ulong)httpContext.Items[GuildRouteItemKey]!;
        var (_, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, userRepository, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var (playlists, tracks) = await playlistCatalogService.ListAsync(guildId, cancellationToken);
        var tracksByPlaylistId = tracks.GroupBy(track => track.PlaylistId)
            .ToDictionary(group => group.Key, group => group.ToList());
        var response = new List<PlaylistSummaryResponse>(playlists.Count);

        foreach (var playlist in playlists)
        {
            tracksByPlaylistId.TryGetValue(playlist.Id, out var playlistTracks);
            response.Add(new PlaylistSummaryResponse(
                playlist.Id.ToString(),
                playlist.Name,
                playlist.TrackCount,
                TrackResponseMapper.SumDurations(playlistTracks ?? []),
                playlist.ArtworkUri ?? TrackResponseMapper.FindPlaylistArtworkUri(playlistTracks ?? []))
            );
        }

        return HttpResults.Ok(response);
    }

    /// <summary>
    /// Returns the authorized playlist&apos;s ordered, decodable track details.
    /// </summary>
    /// <param name="playlistId">The playlist id value for this operation.</param>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="userRepository">The injected persistence contract used by this operation.</param>
    /// <param name="playlistRepository">The injected persistence contract used by this operation.</param>
    /// <param name="playlistCatalogService">Coordinates authorized playlist catalog operations.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> GetAsync(
        long playlistId,
        HttpContext httpContext,
        IMobileAppUserRepository userRepository,
        IPlaylistRepository playlistRepository,
        PlaylistCatalogService playlistCatalogService,
        CancellationToken cancellationToken
    )
    {
        var (
            playlist,
            accessError
        ) = await RequirePlaylistAccessAsync(playlistId, httpContext, userRepository, playlistRepository, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var tracks = await playlistCatalogService.GetTracksAsync(playlist!.Id, cancellationToken);

        return HttpResults.Ok(MapDetail(playlist, tracks));
    }

    /// <summary>
    /// Normalizes a playlist name and creates an empty guild playlist, returning conflicts for duplicates.
    /// </summary>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="request">The client request to validate and process.</param>
    /// <param name="userRepository">The injected persistence contract used by this operation.</param>
    /// <param name="playlistCatalogService">Coordinates authorized playlist catalog operations.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> CreateAsync(
        HttpContext httpContext,
        CreatePlaylistRequest request,
        IMobileAppUserRepository userRepository,
        PlaylistCatalogService playlistCatalogService,
        CancellationToken cancellationToken
    )
    {
        var guildId = (ulong)httpContext.Items[GuildRouteItemKey]!;
        var (_, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, userRepository, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var result = await playlistCatalogService.CreateAsync(guildId, request.GetPlaylistName(), cancellationToken);

        return result.Status switch
        {
            PlaylistCatalogStatus.InvalidName => HttpResults.BadRequest(new { ErrorMessage = "Invalid playlist name." }),
            PlaylistCatalogStatus.AlreadyExists => HttpResults.Conflict(new { ErrorMessage = $"Playlist '{result.Name}' already exists." }),
            PlaylistCatalogStatus.LimitReached => HttpResults.Conflict(new
            {
                ErrorMessage = "Playlist limit reached.",
                ErrorCode = PlaylistLimitReachedErrorCode
            }),
            _ => HttpResults.Created(
                $"/api/playlists/{result.Id}",
                new PlaylistSummaryResponse(result.Id!.Value.ToString(), result.Name!, 0, 0)
            )
        };
    }

    /// <summary>
    /// Renames an authorized playlist after name validation, mapping uniqueness conflicts to HTTP Conflict.
    /// </summary>
    /// <param name="playlistId">The playlist id value for this operation.</param>
    /// <param name="request">The client request to validate and process.</param>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="userRepository">The injected persistence contract used by this operation.</param>
    /// <param name="playlistRepository">The injected persistence contract used by this operation.</param>
    /// <param name="playlistCatalogService">Coordinates authorized playlist catalog operations.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> SetArtworkAsync(
        long playlistId,
        SetPlaylistArtworkRequest request,
        HttpContext httpContext,
        IMobileAppUserRepository userRepository,
        IPlaylistRepository playlistRepository,
        PlaylistCatalogService playlistCatalogService,
        CancellationToken cancellationToken
    )
    {
        var (playlist, accessError) = await RequirePlaylistAccessAsync(
            playlistId,
            httpContext,
            userRepository,
            playlistRepository,
            cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var status = await playlistCatalogService.SetArtworkAsync(playlist!.Id, request.ArtworkUri, cancellationToken);

        return status switch
        {
            PlaylistCatalogStatus.InvalidArtwork => HttpResults.BadRequest(new
            {
                ErrorMessage = "Artwork must be an absolute HTTP or HTTPS URL of at most 2048 characters, or null."
            }),
            PlaylistCatalogStatus.Success => HttpResults.NoContent(),
            _ => HttpResults.NotFound(new { ErrorMessage = "Playlist was not found." })
        };
    }

    /// <summary>Renames an authorized playlist after validating its name and checking guild name uniqueness.</summary>
    public static async Task<IResult> RenameAsync(
        long playlistId,
        RenamePlaylistRequest request,
        HttpContext httpContext,
        IMobileAppUserRepository userRepository,
        IPlaylistRepository playlistRepository,
        PlaylistCatalogService playlistCatalogService,
        CancellationToken cancellationToken
    )
    {
        var (
            playlist,
            accessError
        ) = await RequirePlaylistAccessAsync(playlistId, httpContext, userRepository, playlistRepository, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var result = await playlistCatalogService.RenameAsync(playlist!, request.NewName, cancellationToken);

        return result.Status switch
        {
            PlaylistCatalogStatus.InvalidName => HttpResults.BadRequest(new { ErrorMessage = "Invalid playlist name." }),
            PlaylistCatalogStatus.AlreadyExists => HttpResults.Conflict(new { ErrorMessage = $"Playlist '{result.Name}' already exists." }),
            PlaylistCatalogStatus.Success => HttpResults.NoContent(),
            _ => HttpResults.NotFound(new { ErrorMessage = "Playlist was not found." })
        };
    }

    /// <summary>
    /// Deletes a playlist only after confirming guild access.
    /// </summary>
    /// <param name="playlistId">The playlist id value for this operation.</param>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="userRepository">The injected persistence contract used by this operation.</param>
    /// <param name="playlistRepository">The injected persistence contract used by this operation.</param>
    /// <param name="playlistCatalogService">Coordinates authorized playlist catalog operations.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> DeleteAsync(
        long playlistId,
        HttpContext httpContext,
        IMobileAppUserRepository userRepository,
        IPlaylistRepository playlistRepository,
        PlaylistCatalogService playlistCatalogService,
        CancellationToken cancellationToken
    )
    {
        var (
            playlist,
            accessError
        ) = await RequirePlaylistAccessAsync(playlistId, httpContext, userRepository, playlistRepository, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var deleted = await playlistCatalogService.DeleteAsync(playlist!.Id, cancellationToken);

        return deleted ? HttpResults.NoContent() : HttpResults.NotFound(new { ErrorMessage = "Playlist was not found." });
    }

    /// <summary>
    /// Removes an existing ordered playlist track after validating access and track number.
    /// </summary>
    /// <param name="playlistId">The playlist id value for this operation.</param>
    /// <param name="trackNumber">The track number value for this operation.</param>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="userRepository">The injected persistence contract used by this operation.</param>
    /// <param name="playlistRepository">The injected persistence contract used by this operation.</param>
    /// <param name="playlistCatalogService">Coordinates authorized playlist catalog operations.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> RemoveTrackAsync(
        long playlistId,
        int trackNumber,
        HttpContext httpContext,
        IMobileAppUserRepository userRepository,
        IPlaylistRepository playlistRepository,
        PlaylistCatalogService playlistCatalogService,
        CancellationToken cancellationToken
    )
    {
        var (
            playlist,
            accessError
        ) = await RequirePlaylistAccessAsync(playlistId, httpContext, userRepository, playlistRepository, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var status = await playlistCatalogService.RemoveTrackAsync(playlist!.Id, trackNumber, cancellationToken);

        return status switch
        {
            PlaylistCatalogStatus.InvalidTrackNumber => HttpResults.BadRequest(new { ErrorMessage = "Invalid track number." }),
            PlaylistCatalogStatus.TrackNotFound => HttpResults.NotFound(new { ErrorMessage = "Playlist track was not found." }),
            _ => HttpResults.NoContent()
        };
    }

    /// <summary>
    /// Queues a durable bot command to resolve and add a supplied track URL to an authorized playlist.
    /// </summary>
    /// <param name="playlistId">The playlist id value for this operation.</param>
    /// <param name="request">The client request to validate and process.</param>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="userRepository">The injected persistence contract used by this operation.</param>
    /// <param name="playlistRepository">The injected persistence contract used by this operation.</param>
    /// <param name="commandsRepository">The injected persistence contract used by this operation.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> AddTrackAsync(
        long playlistId,
        AddSongRequest request,
        HttpContext httpContext,
        IMobileAppUserRepository userRepository,
        IPlaylistRepository playlistRepository,
        IBotControlCommandsRepository commandsRepository,
        CancellationToken cancellationToken
    )
    {
        var (
            playlist,
            accessError
        ) = await RequirePlaylistAccessAsync(playlistId, httpContext, userRepository, playlistRepository, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        if (string.IsNullOrWhiteSpace(request.SongUrl))
        {
            return HttpResults.BadRequest(new { ErrorMessage = "Song URL is required." });
        }

        var discordUserId = ApiUserContext.TryGetDiscordUserId(httpContext, out var userId) ? userId : 0;
        var payloadJson = JsonSerializer.Serialize(new PlaylistTrackCommandPayload(
            playlist!.Id.ToString(),
            playlist.Name,
            request.SongUrl.Trim()
        ));
        var command = await commandsRepository.EnqueueAsync(
            playlist.GuildId,
            discordUserId,
            BotControlCommandTypes.AddSong,
            payloadJson,
            cancellationToken
        );

        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    /// <summary>
    /// Queues a durable bot command to load an authorized playlist into playback.
    /// </summary>
    /// <param name="playlistId">The playlist id value for this operation.</param>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="userRepository">The injected persistence contract used by this operation.</param>
    /// <param name="playlistRepository">The injected persistence contract used by this operation.</param>
    /// <param name="commandsRepository">The injected persistence contract used by this operation.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> LoadAsync(
        long playlistId,
        HttpContext httpContext,
        IMobileAppUserRepository userRepository,
        IPlaylistRepository playlistRepository,
        IBotControlCommandsRepository commandsRepository,
        CancellationToken cancellationToken
    )
    {
        var (
            playlist,
            accessError
        ) = await RequirePlaylistAccessAsync(playlistId, httpContext, userRepository, playlistRepository, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var discordUserId = ApiUserContext.TryGetDiscordUserId(httpContext, out var userId) ? userId : 0;
        var payloadJson = JsonSerializer.Serialize(new PlaylistCommandPayload(playlist!.Id.ToString(), playlist.Name));
        var command = await commandsRepository.EnqueueAsync(
            playlist.GuildId,
            discordUserId,
            BotControlCommandTypes.LoadPlaylist,
            payloadJson,
            cancellationToken
        );

        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    /// <summary>
    /// Validates a playlist import request and queues a durable bot command to resolve its URL.
    /// </summary>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="request">The client request to validate and process.</param>
    /// <param name="userRepository">The injected persistence contract used by this operation.</param>
    /// <param name="commandsRepository">The injected persistence contract used by this operation.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> ImportAsync(
        HttpContext httpContext,
        ImportPlaylistRequest request,
        IMobileAppUserRepository userRepository,
        IBotControlCommandsRepository commandsRepository,
        CancellationToken cancellationToken
    )
    {
        var guildId = (ulong)httpContext.Items[GuildRouteItemKey]!;
        var (
            discordUserId,
            accessError
        ) = await ApiUserContext.RequireGuildAccessAsync(httpContext, userRepository, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        if (
            !PlaylistNameValidator.TryNormalize(
            request.Name,
            out var playlistName
            )
        )
        {
            return HttpResults.BadRequest(new { ErrorMessage = "Invalid playlist name." });
        }

        if (string.IsNullOrWhiteSpace(request.Url))
        {
            return HttpResults.BadRequest(new { ErrorMessage = "Playlist URL is required." });
        }

        var payloadJson = JsonSerializer.Serialize(new PlaylistImportCommandPayload(playlistName, request.Url.Trim()));
        var command = await commandsRepository.EnqueueAsync(
            guildId,
            discordUserId,
            BotControlCommandTypes.ImportPlaylist,
            payloadJson,
            cancellationToken
        );

        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    /// <summary>
    /// Loads a valid playlist and checks the authenticated user&apos;s access to its guild.
    /// </summary>
    /// <param name="playlistId">The playlist id value for this operation.</param>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="userRepository">The injected persistence contract used by this operation.</param>
    /// <param name="playlistRepository">The injected persistence contract used by this operation.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    private static async Task<(
        PlaylistRecord? Playlist,
        IResult? Error)> RequirePlaylistAccessAsync(
        long playlistId,
        HttpContext httpContext,
        IMobileAppUserRepository userRepository,
        IPlaylistRepository playlistRepository,
        CancellationToken cancellationToken
    )
    {
        if (playlistId <= 0)
        {
            return (null, HttpResults.BadRequest(new { ErrorMessage = "Invalid playlist id." }
        ));
        }

        var playlist = await playlistRepository.GetByIdAsync(playlistId, cancellationToken);

        if (playlist is null)
        {
            return (null, HttpResults.NotFound(new { ErrorMessage = "Playlist was not found." }));
        }

        var (
            _,
            accessError
        ) = await ApiUserContext.RequireGuildAccessAsync(httpContext, userRepository, playlist.GuildId, cancellationToken);

        return accessError is null ? (playlist, null) : (null, accessError);
    }

    /// <summary>
    /// Builds playlist detail from decodable tracks while preserving the stored track count and total duration.
    /// </summary>
    /// <param name="playlist">The playlist value for this operation.</param>
    /// <param name="tracks">The tracks value for this operation.</param>
    /// <returns>The computed map detail result.</returns>
    private static PlaylistDetailResponse MapDetail(PlaylistRecord playlist, IReadOnlyList<PlaylistTrackRecord> tracks)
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
            playlist.ArtworkUri ?? TrackResponseMapper.FindPlaylistArtworkUri(tracks)
        );
    }
}
