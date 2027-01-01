using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Identity.Api;

/// <summary>Validates the caller and request scope for identity operations.</summary>
internal static class IdentityFilters
{
    /// <summary>Requires a service token without user or guild delegation.</summary>
    internal static ValueTask<object?> RequireServiceAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var caller = context.HttpContext.User;
        var authorized = !caller.HasClaim(claim => claim.Type == JwtRegisteredClaimNames.Sub)
            && !HasGuildClaims(caller);

        return authorized ? next(context) : Forbidden();
    }

    /// <summary>Requires a single user subject without guild delegation.</summary>
    internal static ValueTask<object?> RequireUserAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var caller = context.HttpContext.User;
        var authorized = caller.FindAll(JwtRegisteredClaimNames.Sub).Count() == AppConstants.SingleValueCount
            && !HasGuildClaims(caller)
            && IdentityClaims.UserId(context.HttpContext) != AppConstants.InvalidId;

        return authorized ? next(context) : Forbidden();
    }

    /// <summary>Requires a guild delegation without a user-only subject.</summary>
    internal static ValueTask<object?> RequireGuildAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var caller = context.HttpContext.User;
        var authorized = !caller.HasClaim(claim => claim.Type == JwtRegisteredClaimNames.Sub)
            && InternalAuthentication.HasDelegatedGuild(caller, IdentityClaims.GuildId(context.HttpContext));

        return authorized ? next(context) : Forbidden();
    }

    /// <summary>Detects any guild-specific claim, including incomplete delegations.</summary>
    private static bool HasGuildClaims(ClaimsPrincipal caller) =>
        caller.HasClaim(claim => claim.Type is InternalTokenIssuer.ActorClaim or InternalTokenIssuer.GuildClaim);

    /// <summary>Rejects an invalid caller scope without invoking the handler.</summary>
    private static ValueTask<object?> Forbidden() =>
        ValueTask.FromResult<object?>(Results.StatusCode(StatusCodes.Status403Forbidden));

    /// <summary>Accepts only requests issued by the mobile gateway.</summary>
    internal static async ValueTask<object?> RequireGatewayAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        httpContext.Response.Headers.CacheControl = InternalHttpDefaults.NoStore;
        var issuers = httpContext.User.FindAll(JwtRegisteredClaimNames.Iss).ToArray();

        if (issuers.Length != AppConstants.SingleValueCount
            || issuers[0].Value != InternalServiceNames.MobileGateway)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        return await next(context);
    }
}
