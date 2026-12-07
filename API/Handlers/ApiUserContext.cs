using DC_bot.Interface.Service.Persistence.Guilds;
using DC_bot.Interface.Service.Persistence.MobileApps;
using DC_bot.Repositories.Guilds;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace API.Handlers;

/// <summary>
/// Extracts the authenticated actor and maps Identity's guild access decisions to HTTP.
/// </summary>
internal static class ApiUserContext
{
    internal static bool TryGetDiscordUserId(HttpContext httpContext, out ulong discordUserId)
    {
        var userIdValue = httpContext.User.FindFirst("sub")?.Value;

        return ulong.TryParse(userIdValue, out discordUserId) && discordUserId != 0;
    }

    internal static async Task<(ulong DiscordUserId, IResult? Error)> RequireGuildAccessAsync(
        HttpContext httpContext,
        IMobileAppUserRepository userRepository,
        ulong guildId,
        CancellationToken cancellationToken)
    {
        if (!TryGetDiscordUserId(httpContext, out var discordUserId))
        {
            return (0, HttpResults.Unauthorized());
        }

        var configuredAccessCheck = httpContext.RequestServices?.GetService<ICheckGuildAccessUseCase>();

        if (configuredAccessCheck is not null)
        {
            var decision = await configuredAccessCheck.ExecuteAsync(discordUserId, guildId, cancellationToken);

            return (discordUserId, ToGuildAccessError(httpContext, decision));
        }

        // Compatibility for callers still accepting the original membership repository.
        var guildAccessRepository = new LegacyGuildAccessRepository(
            userRepository,
            () => httpContext.RequestServices!.GetRequiredService<IGuildDataRepository>());

        var checkGuildAccessUseCase = new CheckGuildAccessUseCase(guildAccessRepository);
        var access = await checkGuildAccessUseCase.ExecuteAsync(discordUserId, guildId, cancellationToken);

        return (discordUserId, ToGuildAccessError(httpContext, access));
    }

    internal static IResult? ToGuildAccessError(HttpContext httpContext, GuildAccessStatus access)
    {
        switch (access)
        {
            case GuildAccessStatus.Allowed:
                return null;
            case GuildAccessStatus.NotFound:
                return HttpResults.NotFound(new { ErrorMessage = "Guild not found." });
            case GuildAccessStatus.Forbidden:
                return HttpResults.Forbid();
            case GuildAccessStatus.PremiumRequired:
                httpContext.Response.Headers.CacheControl = "no-store";

                return HttpResults.Json(
                    new { ErrorCode = "PremiumRequired", ErrorMessage = "not premium member" },
                    statusCode: StatusCodes.Status403Forbidden);
            default:
                throw new ArgumentOutOfRangeException(nameof(access));
        }
    }
}
