using System.Collections.Immutable;
using System.Security.Claims;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playlists.Contracts.CreatePlaylistSnapshot;
using MelodiasMario.Playlists.Contracts.PlaylistTrackSnapshot;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;

namespace MelodiasMario.Playlists.Api.Features.PlaylistSnapshot;

/// <summary>Playback reads ordered snapshots. The mobile API can also save an authorized queue.</summary>
public static class PlaylistSnapshotEndpoints
{
    public static void Map(WebApplication app, bool allowWrites)
    {
        var group = app.MapGroup("/internal/v1/guilds/{guildId}/playlist-snapshots")
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(async (context, next) =>
            {
                // Standalone copy verification has no Identity admission filter.
                if (!context.HttpContext.User.HasClaim("iss", "playback"))
                {
                    return Results.StatusCode(StatusCodes.Status403Forbidden);
                }

                return await next(context);
            });

        MapOperations(group, allowWrites);
    }

    internal static void MapOperations(RouteGroupBuilder group, bool allowWrites)
    {
        if (allowWrites)
        {
            group.MapPost("", CreateAsync);
        }

        group.MapGet("", ReadAsync);
    }

    private static bool IsPlayback(ClaimsPrincipal caller, ulong guildId)
    {
        return (caller.HasClaim("iss", "playback") || caller.HasClaim("iss", "playback-mobile")) && InternalAuthentication.HasDelegatedGuild(caller, guildId);
    }

    private static async Task<IResult> CreateAsync(
        ulong guildId, ClaimsPrincipal caller, CreatePlaylistSnapshotContract request,
        CreatePlaylistFromSnapshotUseCase createPlaylistFromSnapshotUseCase, CancellationToken cancellationToken)
    {
        var mobileSave = caller.HasClaim("iss", "mobile-gateway") && InternalAuthentication.HasDelegatedGuild(caller, guildId);

        if ((!IsPlayback(caller, guildId) && !mobileSave) || !ulong.TryParse(caller.FindFirst("actor_id")?.Value, out var userId))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        if (request.Tracks is null || request.Tracks.Any(track => track is null))
        {
            return Results.BadRequest(new CreateSnapshotResponse(null, "InvalidQueueSnapshot"));
        }

        var snapshot = new MelodiasMario.Playlists.Core.Playlists.Models.PlaylistSnapshot(guildId, userId, request.RequestId, request.Name,
            request.Tracks.Select(track => new SnapshotTrack(track.OccurrenceId, track.Identifier, track.Url)).ToImmutableArray());
        var result = await createPlaylistFromSnapshotUseCase.ExecuteAsync(snapshot, cancellationToken);
        var response = new CreateSnapshotResponse(result.PlaylistId, result.ErrorCode);

        return result.ErrorCode switch
        {
            null => Results.Json(response, statusCode: StatusCodes.Status201Created),
            "InvalidPlaylistName" or "InvalidQueueSnapshot" => Results.BadRequest(response),
            _ => Results.Conflict(response)
        };
    }

    private static async Task<IResult> ReadAsync(
        ulong guildId, ClaimsPrincipal caller, long? playlistId, string? name,
        GetPlaylistSnapshotUseCase getPlaylistSnapshotUseCase, CancellationToken cancellationToken)
    {
        if (!IsPlayback(caller, guildId))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var playlist = await getPlaylistSnapshotUseCase.ExecuteAsync(guildId, playlistId, name, cancellationToken);

        return playlist is null ? Results.NotFound() : Results.Ok(new PlaylistTrackSnapshotContract(
            playlist.GuildId, playlist.PlaylistId, playlist.Name, playlist.Tracks.Select(track =>
                new StoredTrack(track.OrderNumber, track.Source, track.TrackIdentifier, track.TrackUri)).ToArray()));
    }
}
