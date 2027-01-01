using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Identity.Api;

/// <summary>Reads Identity caller identifiers using invariant unsigned decimal syntax.</summary>
internal static class IdentityClaims
{
    /// <summary>Reads the delegated actor or, for user-scoped calls, the subject.</summary>
    internal static ulong UserId(HttpContext httpContext)
    {
        var actorId = ReadId(httpContext, InternalTokenIssuer.ActorClaim);

        return actorId != AppConstants.InvalidId
            ? actorId
            : ReadId(httpContext, JwtRegisteredClaimNames.Sub);
    }

    /// <summary>Reads the delegated guild identifier.</summary>
    internal static ulong GuildId(HttpContext httpContext)
    {
        return ReadId(httpContext, InternalTokenIssuer.GuildClaim);
    }

    /// <summary>Returns the parsed identifier or zero for an invalid claim.</summary>
    private static ulong ReadId(HttpContext httpContext, string claimType)
    {
        var value = httpContext.User.FindFirst(claimType)?.Value;

        return ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : AppConstants.InvalidId;
    }
}
