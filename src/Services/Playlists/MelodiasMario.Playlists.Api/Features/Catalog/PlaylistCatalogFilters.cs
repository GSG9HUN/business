using System.IdentityModel.Tokens.Jwt;
using MelodiasMario.InternalHttp.Constants;

namespace MelodiasMario.Playlists.Api.Features.Catalog;

/// <summary>Validates the caller and request scope for playlist catalog operations.</summary>
internal static class PlaylistCatalogFilters
{
    /// <summary>Accepts only playback service credentials for durable commands.</summary>
    internal static async ValueTask<object?> RequirePlaybackAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next
    )
    {
        if (!context.HttpContext.User.HasClaim(JwtRegisteredClaimNames.Iss, InternalServiceNames.Playback)
            && !context.HttpContext.User.HasClaim(JwtRegisteredClaimNames.Iss, InternalServiceNames.MobilePlayback))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        return await next(context);
    }
}
