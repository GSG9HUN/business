using System.Text.Json;
using MelodiasMario.MobileGateway.Constants;
using MelodiasMario.MobileGateway.Core.Playlists;
using MelodiasMario.MobileGateway.Mapping;
using MelodiasMario.MobileGateway.Public.Errors;
using MelodiasMario.MobileGateway.Public.Mapping;
using MelodiasMario.MobileGateway.Public.Requests.Playlists;
using MelodiasMario.MobileGateway.Public.Responses.Playlists;
using MelodiasMario.MobileGateway.Services.Playback;
using MelodiasMario.Playback.Contracts.BotCommands.Payloads;
using HttpConstants = MelodiasMario.InternalHttp.Constants.AppConstants;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Handlers.Playlists;

/// <summary>Authorizes playlist requests and presents owner outcomes.</summary>
public static class PlaylistHandlers
{
    private const string InvalidNameStatus = "InvalidName";
    private const string AlreadyExistsStatus = "AlreadyExists";
    private const string LimitReachedStatus = "LimitReached";
    private const string LimitReachedCode = "PlaylistLimitReached";
    private const string CreatedStatus = "Created";
    private const string UpdatedStatus = "Updated";
    private const string InvalidArtworkStatus = "InvalidArtwork";
    private const string TargetChangedStatus = "TargetChanged";
    private const string InvalidTrackNumberStatus = "InvalidTrackNumber";
    private const string RemovedStatus = "Removed";

    /// <summary>Lists playlists with decoded durations and cover art.</summary>
    public static async Task<IResult> ListAsync(
        HttpContext httpContext,
        IdentityClient identity,
        PlaylistQueryService playlistQueries,
        CancellationToken cancellationToken
    )
    {
        var guildId = (ulong)httpContext.Items[GatewayRequestKeys.GuildId]!;
        var (_, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var (playlists, tracksByPlaylistId, metadata) = await playlistQueries.ListAsync(guildId, cancellationToken);
        var mapper = new TrackResponseMapper(metadata);
        var response = new List<PlaylistSummaryResponse>(playlists.Count);

        foreach (var playlist in playlists)
        {
            var tracks = tracksByPlaylistId[playlist.Id].ToArray();

            response.Add(new PlaylistSummaryResponse(
                playlist.Id.ToString(),
                playlist.Name,
                playlist.TrackCount,
                mapper.SumDurations(tracks),
                playlist.ArtworkUri ?? mapper.FindPlaylistArtworkUri(tracks)
            ));
        }

        return HttpResults.Ok(response);
    }

    /// <summary>Checks access to the owning guild before resolving playlist tracks.</summary>
    public static async Task<IResult> GetAsync(
        long playlistId,
        HttpContext httpContext,
        IdentityClient identity,
        PlaylistClient catalog,
        PlaylistQueryService playlistQueries,
        CancellationToken cancellationToken
    )
    {
        var (playlist, accessError) = await RequirePlaylistAccessAsync(playlistId, httpContext, identity, catalog, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var (tracks, metadata) = await playlistQueries.ReadTracksAsync(playlist!.GuildId, [playlist.Id], cancellationToken);
        return HttpResults.Ok(MapDetail(new TrackResponseMapper(metadata), playlist, tracks));
    }

    /// <summary>Creates a playlist for the authorized guild and maps owner validation errors.</summary>
    public static async Task<IResult> CreateAsync(
        HttpContext httpContext,
        CreatePlaylistRequest request,
        IdentityClient identity,
        PlaylistClient catalog,
        CancellationToken cancellationToken
    )
    {
        var guildId = (ulong)httpContext.Items[GatewayRequestKeys.GuildId]!;
        var (_, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var name = request.PlaylistName?.Trim();

        if (string.IsNullOrEmpty(name))
        {
            return DomainToHttpMapper.ToHttpError(ApiErrorCode.InvalidInput, "Invalid playlist name.");
        }

        var result = await catalog.CreateAsync(guildId, name, cancellationToken);

        switch (result.Status)
        {
            case InvalidNameStatus:
                return DomainToHttpMapper.ToHttpError(ApiErrorCode.InvalidInput, "Invalid playlist name.");
            case AlreadyExistsStatus:
                return DomainToHttpMapper.ToHttpError(ApiErrorCode.Conflict, $"Playlist '{name}' already exists.");
            case LimitReachedStatus:
                return HttpResults.Conflict(new
                {
                    ErrorMessage = "Playlist limit reached.",
                    ErrorCode = LimitReachedCode
                });
            case CreatedStatus:
                var playlistId = result.PlaylistId
                    ?? throw new JsonException("Created playlist did not return an ID.");

                return HttpResults.Created(
                    $"/api/playlists/{playlistId}",
                    new PlaylistSummaryResponse(playlistId.ToString(), name, AppConstants.EmptyTrackCount, AppConstants.EmptyDurationSeconds));
            default:
                throw new JsonException("Unknown playlist creation result.");
        }
    }

    /// <summary>Reports the outcome of an authorized cover change.</summary>
    public static async Task<IResult> SetArtworkAsync(
        long playlistId,
        SetPlaylistArtworkRequest request,
        HttpContext httpContext,
        IdentityClient identity,
        PlaylistClient catalog,
        CancellationToken cancellationToken
    )
    {
        var (playlist, accessError) = await RequirePlaylistAccessAsync(playlistId, httpContext, identity, catalog, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var status = await catalog.SetArtworkAsync(playlist!, request.ArtworkUri, cancellationToken);

        return status switch
        {
            UpdatedStatus => HttpResults.NoContent(),
            InvalidArtworkStatus => DomainToHttpMapper.ToHttpError(
                ApiErrorCode.InvalidInput,
                "Artwork must be an absolute HTTP or HTTPS URL of at most 2048 characters, or null."
            ),
            TargetChangedStatus => DomainToHttpMapper.ToHttpError(ApiErrorCode.NotFound, "Playlist was not found."),
            _ => throw new JsonException("Unknown playlist mutation result.")
        };
    }

    /// <summary>Maps owner validation and conflicts to mobile rename responses.</summary>
    public static async Task<IResult> RenameAsync(
        long playlistId,
        RenamePlaylistRequest request,
        HttpContext httpContext,
        IdentityClient identity,
        PlaylistClient catalog,
        CancellationToken cancellationToken
    )
    {
        var (playlist, accessError) = await RequirePlaylistAccessAsync(playlistId, httpContext, identity, catalog, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var status = await catalog.RenameAsync(playlist!, request.NewName ?? string.Empty, cancellationToken);

        return status switch
        {
            UpdatedStatus => HttpResults.NoContent(),
            InvalidNameStatus => DomainToHttpMapper.ToHttpError(ApiErrorCode.InvalidInput, "Invalid playlist name."),
            AlreadyExistsStatus => DomainToHttpMapper.ToHttpError(
                ApiErrorCode.Conflict,
                $"Playlist '{request.NewName?.Trim()}' already exists."
            ),
            TargetChangedStatus => DomainToHttpMapper.ToHttpError(ApiErrorCode.NotFound, "Playlist was not found."),
            _ => throw new JsonException("Unknown playlist mutation result.")
        };
    }

    /// <summary>Deletes an authorized playlist.</summary>
    public static async Task<IResult> DeleteAsync(
        long playlistId,
        HttpContext httpContext,
        IdentityClient identity,
        PlaylistClient catalog,
        CancellationToken cancellationToken
    )
    {
        var (playlist, accessError) = await RequirePlaylistAccessAsync(playlistId, httpContext, identity, catalog, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var status = await catalog.DeleteAsync(playlist!, cancellationToken);

        return status switch
        {
            UpdatedStatus => HttpResults.NoContent(),
            TargetChangedStatus => DomainToHttpMapper.ToHttpError(ApiErrorCode.NotFound, "Playlist was not found."),
            _ => throw new JsonException("Unknown playlist mutation result.")
        };
    }

    /// <summary>Maps owner track removal outcomes to mobile responses.</summary>
    public static async Task<IResult> RemoveTrackAsync(
        long playlistId,
        int trackNumber,
        HttpContext httpContext,
        IdentityClient identity,
        PlaylistClient catalog,
        CancellationToken cancellationToken
    )
    {
        var (playlist, accessError) = await RequirePlaylistAccessAsync(playlistId, httpContext, identity, catalog, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var status = await catalog.RemoveTrackAsync(playlist!, trackNumber, cancellationToken);

        if (status == InvalidTrackNumberStatus)
        {
            return DomainToHttpMapper.ToHttpError(ApiErrorCode.InvalidInput, "Invalid track number.");
        }

        if (status != RemovedStatus)
        {
            return DomainToHttpMapper.ToHttpError(ApiErrorCode.NotFound, "Playlist track was not found.");
        }

        return HttpResults.NoContent();
    }

    /// <summary>Validates the track query and playlist access before submission.</summary>
    public static async Task<IResult> AddTrackAsync(
        long playlistId,
        AddSongRequest request,
        HttpContext httpContext,
        IdentityClient identity,
        PlaylistClient catalog,
        MobileCommandClient commands,
        CancellationToken cancellationToken
    )
    {
        var (playlist, accessError) = await RequirePlaylistAccessAsync(playlistId, httpContext, identity, catalog, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        if (!PlaylistSource.IsValid(request.SongUrl))
        {
            return DomainToHttpMapper.ToHttpError(ApiErrorCode.InvalidInput, "Song URL is required.");
        }

        var discordUserId = ApiUserContext.TryGetDiscordUserId(httpContext, out var userId) ? userId : HttpConstants.InvalidId;
        var payloadJson = JsonSerializer.Serialize(new PlaylistTrackCommandPayload(playlist!.Id.ToString(), playlist.Name, request.SongUrl.Trim()));
        var command = await commands.EnqueueAsync(playlist.GuildId, discordUserId, BotControlCommandTypes.AddSong, payloadJson, cancellationToken);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    public static async Task<IResult> LoadAsync(
        long playlistId,
        HttpContext httpContext,
        IdentityClient identity,
        PlaylistClient catalog,
        MobileCommandClient commands,
        CancellationToken cancellationToken
    )
    {
        var (playlist, accessError) = await RequirePlaylistAccessAsync(playlistId, httpContext, identity, catalog, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var discordUserId = ApiUserContext.TryGetDiscordUserId(httpContext, out var userId) ? userId : HttpConstants.InvalidId;
        var payloadJson = JsonSerializer.Serialize(new PlaylistCommandPayload(playlist!.Id.ToString(), playlist.Name));
        var command = await commands.EnqueueAsync(playlist.GuildId, discordUserId, BotControlCommandTypes.LoadPlaylist, payloadJson, cancellationToken);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    /// <summary>Validates the name and URL before requesting a playlist import.</summary>
    public static async Task<IResult> ImportAsync(
        HttpContext httpContext,
        ImportPlaylistRequest request,
        IdentityClient identity,
        MobileCommandClient commands,
        CancellationToken cancellationToken
    )
    {
        var guildId = (ulong)httpContext.Items[GatewayRequestKeys.GuildId]!;
        var (discordUserId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        if (
            !PlaylistName.TryNormalize(
            request.Name,
            out var playlistName))
        {
            return DomainToHttpMapper.ToHttpError(ApiErrorCode.InvalidInput, "Invalid playlist name.");
        }

        if (!PlaylistSource.IsValid(request.Url))
        {
            return DomainToHttpMapper.ToHttpError(ApiErrorCode.InvalidInput, "Playlist URL is required.");
        }

        var payloadJson = JsonSerializer.Serialize(new PlaylistImportCommandPayload(playlistName, request.Url.Trim()));
        var command = await commands.EnqueueAsync(guildId, discordUserId, BotControlCommandTypes.ImportPlaylist, payloadJson, cancellationToken);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    /// <summary>Resolves the target playlist and verifies access to its owning guild.</summary>
    private static async Task<(PlaylistMetadata? Playlist, IResult? Error)> RequirePlaylistAccessAsync(
        long playlistId,
        HttpContext httpContext,
        IdentityClient identity,
        PlaylistClient catalog,
        CancellationToken cancellationToken
    )
    {
        if (playlistId < AppConstants.MinimumPlaylistId)
        {
            return (null, DomainToHttpMapper.ToHttpError(ApiErrorCode.InvalidInput, "Invalid playlist id."));
        }

        var playlist = await catalog.MetadataAsync(playlistId, cancellationToken);

        if (playlist is null)
        {
            return (null, DomainToHttpMapper.ToHttpError(ApiErrorCode.NotFound, "Playlist was not found."));
        }

        var (_, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, playlist.GuildId, cancellationToken);
        return accessError is null ? (playlist, null) : (null, accessError);
    }

    private static PlaylistDetailResponse MapDetail(TrackResponseMapper mapper, PlaylistMetadata playlist, IReadOnlyList<PlaylistTrack> tracks)
    {
        var responseTracks = tracks.Select(mapper.TryMapPlaylistTrack)
            .Where(track => track is not null)
            .Cast<PlaylistTrackResponse>()
            .ToList();

        return new PlaylistDetailResponse(
            playlist.Id.ToString(),
            playlist.GuildId.ToString(),
            playlist.Name,
            tracks.Count,
            mapper.SumDurations(tracks),
            responseTracks,
            playlist.ArtworkUri ?? mapper.FindPlaylistArtworkUri(tracks));
    }
}
