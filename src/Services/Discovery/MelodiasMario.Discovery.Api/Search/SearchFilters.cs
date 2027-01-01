using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using MelodiasMario.Discovery.Api.Search.Models;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Discovery.Api.Search;

/// <summary>Validates the caller and request scope for search operations.</summary>
internal static class SearchFilters
{
    /// <summary>Checks gateway delegation and preserves provider retry hints.</summary>
    internal static async ValueTask<object?> AuthorizeSearchAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next
    )
    {
        var http = context.HttpContext;
        http.Response.Headers.CacheControl = InternalHttpDefaults.NoStore;

        if (!http.User.HasClaim(JwtRegisteredClaimNames.Iss, InternalServiceNames.MobileGateway)
            || http.User.HasClaim(claim => claim.Type == JwtRegisteredClaimNames.Sub)
            || !ulong.TryParse(
                http.Request.RouteValues[InternalHttpDefaults.GuildRouteKey]?.ToString(),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var guildId
            )
            || !InternalAuthentication.HasDelegatedGuild(http.User, guildId))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            return await next(context);
        }
        catch (MusicSearchException exception)
        {
            if (exception.RetryAfterSeconds is int retry)
            {
                http.Response.Headers.RetryAfter = retry.ToString(CultureInfo.InvariantCulture);
            }

            return Results.Json(new SearchErrorReply(exception.Code, exception.Message), statusCode: exception.StatusCode);
        }
    }
}
