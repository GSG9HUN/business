using System.IdentityModel.Tokens.Jwt;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Identity.Api;

/// <summary>Validates the caller and request scope for guild membership operations.</summary>
internal static class GuildMembershipFilters
{
    /// <summary>Rejects delegated tokens and callers other than Playback.</summary>
    internal static async ValueTask<object?> RequirePlaybackAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next
    )
    {
        var caller = context.HttpContext.User;
        context.HttpContext.Response.Headers.CacheControl = InternalHttpDefaults.NoStore;
        var issuers = caller.FindAll(JwtRegisteredClaimNames.Iss).ToArray();

        if (issuers.Length != AppConstants.SingleValueCount
            || issuers[0].Value != InternalServiceNames.Playback
            || caller.HasClaim(c => c.Type is JwtRegisteredClaimNames.Sub
                or InternalTokenIssuer.ActorClaim
                or InternalTokenIssuer.GuildClaim))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        return await next(context);
    }
}
