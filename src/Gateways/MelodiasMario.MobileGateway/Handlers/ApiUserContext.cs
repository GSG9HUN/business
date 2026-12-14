using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Handlers;

internal static class ApiUserContext
{
    internal static bool TryGetDiscordUserId(HttpContext httpContext, out ulong discordUserId)
    {
        var userIdValue = httpContext.User.FindFirst("sub")?.Value;

        return ulong.TryParse(userIdValue, out discordUserId) && discordUserId != 0;
    }

    internal static async Task<(ulong DiscordUserId, IResult? Error)> RequireGuildAccessAsync(
        HttpContext httpContext,
        IdentityClient identity,
        ulong guildId,
        CancellationToken cancellationToken)
    {
        if (!TryGetDiscordUserId(httpContext, out var discordUserId))
        {
            return (0, HttpResults.Unauthorized());
        }

        var access = await identity.CheckGuildAccessAsync(discordUserId, guildId, cancellationToken);
        return (discordUserId, ToGuildAccessError(httpContext, access));
    }

    internal static IResult? ToGuildAccessError(HttpContext httpContext, GuildAccessStatus access)
    {
        switch (access)
        {
            case GuildAccessStatus.Allowed:
                return null;
            case GuildAccessStatus.NotFound:
                return HttpResults.NotFound(new
                {
                    ErrorMessage = "Guild not found."
                });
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
