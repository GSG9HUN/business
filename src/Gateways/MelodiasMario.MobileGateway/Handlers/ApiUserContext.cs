using MelodiasMario.MobileGateway.Public.Errors;
using MelodiasMario.MobileGateway.Public.Mapping;
using HttpConstants = MelodiasMario.InternalHttp.Constants.AppConstants;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Handlers;

/// <summary>Resolves the mobile caller and maps guild access failures.</summary>
internal static class ApiUserContext
{
    /// <summary>Reads the nonzero user identifier from the authenticated principal.</summary>
    internal static bool TryGetDiscordUserId(HttpContext httpContext, out ulong discordUserId)
    {
        var userIdValue = httpContext.User.FindFirst("sub")?.Value;

        return ulong.TryParse(userIdValue, out discordUserId) && discordUserId != HttpConstants.InvalidId;
    }

    /// <summary>Resolves the authenticated user and verifies guild access.</summary>
    internal static async Task<(ulong DiscordUserId, IResult? Error)> RequireGuildAccessAsync(
        HttpContext httpContext,
        IdentityClient identity,
        ulong guildId,
        CancellationToken cancellationToken)
    {
        if (!TryGetDiscordUserId(httpContext, out var discordUserId))
        {
            return (HttpConstants.InvalidId, HttpResults.Unauthorized());
        }

        var access = await identity.CheckGuildAccessAsync(discordUserId, guildId, cancellationToken);
        return (discordUserId, ToGuildAccessError(httpContext, access));
    }

    /// <summary>Maps a denied guild access decision to the mobile response contract.</summary>
    internal static IResult? ToGuildAccessError(HttpContext httpContext, GuildAccessStatus access)
    {
        switch (access)
        {
            case GuildAccessStatus.Allowed:
                return null;
            case GuildAccessStatus.NotFound:
                return DomainToHttpMapper.ToHttpError(ApiErrorCode.NotFound, "Guild not found.");
            case GuildAccessStatus.Forbidden:
                return HttpResults.Forbid();
            case GuildAccessStatus.PremiumRequired:
                httpContext.Response.Headers.CacheControl = "no-store";

                return HttpResults.Json(
                    new
                    {
                        ErrorCode = "PremiumRequired",
                        ErrorMessage = "not premium member"
                    },
                    statusCode: StatusCodes.Status403Forbidden);
            default:
                throw new ArgumentOutOfRangeException(nameof(access));
        }
    }
}
