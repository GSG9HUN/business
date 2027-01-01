using System.Collections.Immutable;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playlists.Contracts.CreatePlaylistSnapshot;
using MelodiasMario.Playlists.Contracts.PlaylistTrackSnapshot;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;

namespace MelodiasMario.Playlists.Api.Features.PlaylistSnapshot;

/// <summary>Handles playlist snapshot requests and maps responses to the HTTP contract.</summary>
internal static class PlaylistSnapshotHandlers
{
    private const string InvalidSnapshot = "InvalidQueueSnapshot";
    private const string InvalidName = "InvalidPlaylistName";

    /// <summary>Requires a Playback token delegated to this guild.</summary>
    private static bool IsPlayback(ClaimsPrincipal caller, ulong guildId)
    {
        var playback = caller.HasClaim(JwtRegisteredClaimNames.Iss, InternalServiceNames.Playback)
            || caller.HasClaim(JwtRegisteredClaimNames.Iss, InternalServiceNames.MobilePlayback);

        return playback && InternalAuthentication.HasDelegatedGuild(caller, guildId);
    }

    /// <summary>Creates a playlist from an authorized queue snapshot.</summary>
    internal static async Task<IResult> CreateAsync(
        ulong guildId, ClaimsPrincipal caller, CreatePlaylistSnapshotContract request,
        CreatePlaylistFromSnapshotUseCase createPlaylistFromSnapshotUseCase, CancellationToken cancellationToken)
    {
        var mobileSave = caller.HasClaim(JwtRegisteredClaimNames.Iss, InternalServiceNames.MobileGateway)
            && InternalAuthentication.HasDelegatedGuild(caller, guildId);

        if ((!IsPlayback(caller, guildId) && !mobileSave)
            || !ulong.TryParse(caller.FindFirst(InternalTokenIssuer.ActorClaim)?.Value, out var userId))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        if (request.Tracks is null || request.Tracks.Any(track => track is null))
        {
            return Results.BadRequest(new CreateSnapshotResponse(null, InvalidSnapshot));
        }

        var tracks = request.Tracks.Select(track => new SnapshotTrack(track.OccurrenceId, track.Identifier, track.Url))
            .ToImmutableArray();
        var snapshot = new MelodiasMario.Playlists.Core.Playlists.Models.PlaylistSnapshot(
            guildId,
            userId,
            request.RequestId,
            request.Name,
            tracks
        );
        var result = await createPlaylistFromSnapshotUseCase.ExecuteAsync(snapshot, cancellationToken);
        var response = new CreateSnapshotResponse(result.PlaylistId, result.ErrorCode);

        return result.ErrorCode switch
        {
            null => Results.Json(response, statusCode: StatusCodes.Status201Created),
            InvalidName or InvalidSnapshot => Results.BadRequest(response),
            _ => Results.Conflict(response)
        };
    }

    /// <summary>Returns the requested data after validating caller access.</summary>
    internal static async Task<IResult> ReadAsync(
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
