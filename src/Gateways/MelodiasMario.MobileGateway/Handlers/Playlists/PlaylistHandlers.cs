using System.Text.Json;
using MelodiasMario.MobileGateway.Mapping;
using MelodiasMario.MobileGateway.Public.Requests.Playlists;
using MelodiasMario.MobileGateway.Public.Responses.Playlists;
using MelodiasMario.MobileGateway.Services.Playback;
using MelodiasMario.Playback.Contracts.BotCommands.Payloads;
using Catalog = MelodiasMario.Playlists.Contracts.Catalog;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Handlers.Playlists;

public static class PlaylistHandlers
{
    public static async Task<IResult> ListAsync(
        HttpContext httpContext,
        IdentityClient identity,
        PlaylistClient catalog,
        PlaybackOwnerClient playback,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var (_, accessError) = await ApiUserContext.RequireGuildAccessAsync(
            httpContext, identity, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var playlists = await catalog.ListAsync(guildId, cancellationToken);
        var playlistIds = playlists.Select(playlist => playlist.Id).ToArray();
        var storedTracks = await catalog.TracksAsync(guildId, playlistIds, cancellationToken);

        var mapper = await playback.DecodeAsync(guildId, storedTracks.Select(x => x.TrackIdentifier), cancellationToken);
        var tracksByPlaylistId = storedTracks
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
                mapper.SumDurations(tracks ?? []),
                playlist.ArtworkUri ?? mapper.FindPlaylistArtworkUri(tracks ?? [])));
        }

        return HttpResults.Ok(response);
    }

    public static async Task<IResult> GetAsync(
        long playlistId,
        HttpContext httpContext,
        IdentityClient identity,
        PlaylistClient catalog,
        PlaybackOwnerClient playback,
        CancellationToken cancellationToken)
    {
        if (playlistId <= 0)
        {
            return HttpResults.BadRequest(new
            {
                ErrorMessage = "Invalid playlist id."
            });
        }

        var playlist = await catalog.MetadataAsync(playlistId, cancellationToken);

        if (playlist is null)
        {
            return HttpResults.NotFound(new
            {
                ErrorMessage = "Playlist was not found."
            });
        }

        var (_, accessError) = await ApiUserContext.RequireGuildAccessAsync(
            httpContext, identity, playlist.GuildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var tracks = await catalog.TracksAsync(playlist.GuildId, [playlist.Id], cancellationToken);
        var mapper = await playback.DecodeAsync(playlist.GuildId, tracks.Select(x => x.TrackIdentifier), cancellationToken);
        return HttpResults.Ok(MapDetail(mapper, playlist, tracks));
    }

    public static async Task<IResult> CreateAsync(
        HttpContext httpContext,
        CreatePlaylistRequest request,
        IdentityClient identity,
        PlaylistClient catalog,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var (_, accessError) = await ApiUserContext.RequireGuildAccessAsync(
            httpContext, identity, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var name = request.PlaylistName?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return HttpResults.BadRequest(new
            {
                ErrorMessage = "Invalid playlist name."
            });
        }

        var result = await catalog.CreateAsync(guildId, name, cancellationToken);
        switch (result.Status)
        {
            case "InvalidName":
                return HttpResults.BadRequest(new
                {
                    ErrorMessage = "Invalid playlist name."
                });
            case "AlreadyExists":
                return HttpResults.Conflict(new
                {
                    ErrorMessage = $"Playlist '{name}' already exists."
                });
            case "LimitReached":
                return HttpResults.Conflict(new
                {
                    ErrorMessage = "Playlist limit reached.",
                    ErrorCode = "PlaylistLimitReached"
                });
            case "Created":
                var playlistId = result.PlaylistId
                    ?? throw new JsonException("Created playlist did not return an ID.");

                return HttpResults.Created(
                    $"/api/playlists/{playlistId}",
                    new PlaylistSummaryResponse(playlistId.ToString(), name, 0, 0));
            default:
                throw new JsonException("Unknown playlist creation result.");
        }
    }

    public static async Task<IResult> SetArtworkAsync(
        long playlistId,
        SetPlaylistArtworkRequest request,
        HttpContext httpContext,
        IdentityClient identity,
        PlaylistClient catalog,
        CancellationToken cancellationToken)
    {
        var (playlist, accessError) = await RequirePlaylistAccessAsync(
            playlistId,
            httpContext,
            identity,
            catalog,
            cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var status = await catalog.MutateAsync(playlist!, HttpMethod.Put, "/artwork", new Catalog.ArtworkRequest(request.ArtworkUri), cancellationToken);

        return status switch
        {
            "Updated" => HttpResults.NoContent(),
            "InvalidArtwork" => HttpResults.BadRequest(new
            {
                ErrorMessage = "Artwork must be an absolute HTTP or HTTPS URL of at most 2048 characters, or null."
            }),
            "TargetChanged" => HttpResults.NotFound(new { ErrorMessage = "Playlist was not found." }),
            _ => throw new JsonException("Unknown playlist mutation result.")
        };
    }

    public static async Task<IResult> RenameAsync(
        long playlistId,
        RenamePlaylistRequest request,
        HttpContext httpContext,
        IdentityClient identity,
        PlaylistClient catalog,
        CancellationToken cancellationToken)
    {
        var (playlist, accessError) = await RequirePlaylistAccessAsync(playlistId, httpContext, identity, catalog, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var status = await catalog.MutateAsync(playlist!, HttpMethod.Put, "/name", new Catalog.RenamePlaylistRequest(request.NewName ?? "", null), cancellationToken);

        return status switch
        {
            "Updated" => HttpResults.NoContent(),
            "InvalidName" => HttpResults.BadRequest(new { ErrorMessage = "Invalid playlist name." }),
            "AlreadyExists" => HttpResults.Conflict(new { ErrorMessage = $"Playlist '{request.NewName?.Trim()}' already exists." }),
            "TargetChanged" => HttpResults.NotFound(new { ErrorMessage = "Playlist was not found." }),
            _ => throw new JsonException("Unknown playlist mutation result.")
        };
    }

    public static async Task<IResult> DeleteAsync(
        long playlistId,
        HttpContext httpContext,
        IdentityClient identity,
        PlaylistClient catalog,
        CancellationToken cancellationToken)
    {
        var (playlist, accessError) = await RequirePlaylistAccessAsync(playlistId, httpContext, identity, catalog, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var status = await catalog.MutateAsync(playlist!, HttpMethod.Delete, "", null, cancellationToken);

        return status switch
        {
            "Updated" => HttpResults.NoContent(),
            "TargetChanged" => HttpResults.NotFound(new { ErrorMessage = "Playlist was not found." }),
            _ => throw new JsonException("Unknown playlist mutation result.")
        };
    }

    public static async Task<IResult> RemoveTrackAsync(
        long playlistId,
        int trackNumber,
        HttpContext httpContext,
        IdentityClient identity,
        PlaylistClient catalog,
        CancellationToken cancellationToken)
    {
        var (playlist, accessError) = await RequirePlaylistAccessAsync(playlistId, httpContext, identity, catalog, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var status = await catalog.MutateAsync(playlist!, HttpMethod.Delete, $"/tracks/{trackNumber}", null, cancellationToken);

        if (status == "InvalidTrackNumber")
        {
            return HttpResults.BadRequest(new
            {
                ErrorMessage = "Invalid track number."
            });
        }

        if (status != "Removed")
        {
            return HttpResults.NotFound(new
            {
                ErrorMessage = "Playlist track was not found."
            });
        }

        return HttpResults.NoContent();
    }

    public static async Task<IResult> AddTrackAsync(
        long playlistId,
        AddSongRequest request,
        HttpContext httpContext,
        IdentityClient identity,
        PlaylistClient catalog,
        MobileCommandClient commands,
        CancellationToken cancellationToken)
    {
        var (playlist, accessError) = await RequirePlaylistAccessAsync(playlistId, httpContext, identity, catalog, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        if (!PlaylistSource.IsValid(request.SongUrl))
        {
            return HttpResults.BadRequest(new
            {
                ErrorMessage = "Song URL is required."
            });
        }

        var discordUserId = ApiUserContext.TryGetDiscordUserId(httpContext, out var userId) ? userId : 0;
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
        CancellationToken cancellationToken)
    {
        var (playlist, accessError) = await RequirePlaylistAccessAsync(playlistId, httpContext, identity, catalog, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var discordUserId = ApiUserContext.TryGetDiscordUserId(httpContext, out var userId) ? userId : 0;
        var payloadJson = JsonSerializer.Serialize(new PlaylistCommandPayload(playlist!.Id.ToString(), playlist.Name));
        var command = await commands.EnqueueAsync(playlist.GuildId, discordUserId, BotControlCommandTypes.LoadPlaylist, payloadJson, cancellationToken);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    public static async Task<IResult> ImportAsync(
        HttpContext httpContext,
        ImportPlaylistRequest request,
        IdentityClient identity,
        MobileCommandClient commands,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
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
            return HttpResults.BadRequest(new
            {
                ErrorMessage = "Invalid playlist name."
            });
        }

        if (!PlaylistSource.IsValid(request.Url))
        {
            return HttpResults.BadRequest(new
            {
                ErrorMessage = "Playlist URL is required."
            });
        }

        var payloadJson = JsonSerializer.Serialize(new PlaylistImportCommandPayload(playlistName, request.Url.Trim()));
        var command = await commands.EnqueueAsync(guildId, discordUserId, BotControlCommandTypes.ImportPlaylist, payloadJson, cancellationToken);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    private static async Task<(PlaylistMetadata? Playlist, IResult? Error)> RequirePlaylistAccessAsync(
        long playlistId,
        HttpContext httpContext,
        IdentityClient identity,
        PlaylistClient catalog,
        CancellationToken cancellationToken)
    {
        if (playlistId <= 0)
        {
            return (null, HttpResults.BadRequest(new
            {
                ErrorMessage = "Invalid playlist id."
            }));
        }

        var playlist = await catalog.MetadataAsync(playlistId, cancellationToken);

        if (playlist is null)
        {
            return (null, HttpResults.NotFound(new
            {
                ErrorMessage = "Playlist was not found."
            }));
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
