using System.IdentityModel.Tokens.Jwt;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Identity.Api;

/// <summary>Handles playlist access requests and maps responses to the HTTP contract.</summary>
internal static class PlaylistAccessHandlers
{
    /// <summary>Maps the signed actor and the current entitlement observation to the playlist wire contract.</summary>
    internal static async Task<IResult> ReadAsync(
        ulong guildId,
        HttpContext context,
        GetPlaylistAccessUseCase getPlaylistAccessUseCase,
        CancellationToken cancellationToken
    )
    {
        context.Response.Headers.CacheControl = InternalHttpDefaults.NoStore;
        var caller = context.User;

        if (!caller.HasClaim(JwtRegisteredClaimNames.Iss, InternalServiceNames.Playlists)
            || !InternalAuthentication.HasDelegatedGuild(caller, guildId)
            || !ulong.TryParse(caller.FindFirst(InternalTokenIssuer.ActorClaim)?.Value, out var userId))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var access = await getPlaylistAccessUseCase.ExecuteAsync(guildId, userId, cancellationToken);

        if (access is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(new PlaylistAccessReply(
            guildId,
            userId,
            access.IsPremium,
            access.IsMember,
            access.CheckedAtUtc,
            access.PremiumUntilUtc
        ));
    }
}
