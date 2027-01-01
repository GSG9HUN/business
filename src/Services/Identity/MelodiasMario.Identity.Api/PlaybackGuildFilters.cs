using System.IdentityModel.Tokens.Jwt;
using MelodiasMario.InternalHttp.Constants;

namespace MelodiasMario.Identity.Api;

/// <summary>Validates the caller and request scope for playback guild operations.</summary>
internal static class PlaybackGuildFilters
{
    /// <summary>Requires Playback credentials and rejects user-only tokens.</summary>
    internal static async ValueTask<object?> RequirePlaybackAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next
    )
    {
        var caller = context.HttpContext.User;

        if (caller.FindFirst(JwtRegisteredClaimNames.Iss)?.Value != InternalServiceNames.Playback
            || caller.HasClaim(claim => claim.Type == JwtRegisteredClaimNames.Sub))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        return await next(context);
    }
}
