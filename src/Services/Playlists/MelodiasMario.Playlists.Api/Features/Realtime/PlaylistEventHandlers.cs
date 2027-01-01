using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playlists.Contracts.Realtime;
using MelodiasMario.Playlists.Core.Playlists;

namespace MelodiasMario.Playlists.Api.Features.Realtime;

/// <summary>Handles playlist event requests and maps responses to the HTTP contract.</summary>
internal static class PlaylistEventHandlers
{
    /// <summary>Returns the committed playlist changes and their optional operation origins to the gateway.</summary>
    internal static async Task<IResult> ReadAsync(
        ulong guildId,
        long? after,
        ClaimsPrincipal user,
        HttpContext http,
        IPlaylistEventReader playlistEventReader,
        CancellationToken ct
    )
    {
        http.Response.Headers.CacheControl = InternalHttpDefaults.NoStore;

        if (!user.HasClaim(JwtRegisteredClaimNames.Iss, InternalServiceNames.MobileGateway)
            || user.HasClaim(c => c.Type is JwtRegisteredClaimNames.Sub
                or InternalTokenIssuer.ActorClaim
                or InternalTokenIssuer.GuildClaim))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        if (guildId == AppConstants.InvalidId
            || after is < AppConstants.MinimumEventCursor)
        {
            return Results.BadRequest();
        }

        var page = await playlistEventReader.ReadAsync(guildId, after, ct);

        var events = page.Events.Select(entry => new PlaylistEventEnvelope(
            Version: entry.Version,
            PlaylistId: entry.PlaylistId,
            EventName: entry.EventName,
            OriginOperationId: entry.OriginOperationId
        ))
            .ToArray();

        return Results.Ok(new PlaylistEventPage(guildId, page.Head, events));
    }
}
