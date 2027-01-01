using System.IdentityModel.Tokens.Jwt;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Playback.Host.Owner;

/// <summary>Validates the caller and request scope for playback view operations.</summary>
internal static class PlaybackViewFilters
{
    /// <summary>Checks guild route values and rejects delegated read tokens.</summary>
    internal static async ValueTask<object?> AuthorizeReadAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (context.HttpContext.Request.RouteValues.TryGetValue(InternalHttpDefaults.GuildRouteKey, out var value)
            && (!ulong.TryParse(value?.ToString(), out var id)
            || id == AppConstants.InvalidId))
        {
            return Results.BadRequest();
        }

        if (context.HttpContext.User.HasClaim(claim => claim.Type is JwtRegisteredClaimNames.Sub
            or InternalTokenIssuer.ActorClaim
            or InternalTokenIssuer.GuildClaim))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        return await next(context);
    }
}
