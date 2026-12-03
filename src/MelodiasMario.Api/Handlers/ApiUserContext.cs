using HttpResults = Microsoft.AspNetCore.Http.Results;
using MelodiasMario.Application.Guilds.Authorization;
using MelodiasMario.Interface.Service.Persistence.Guilds;
using MelodiasMario.Interface.Service.Persistence.MobileApps;

namespace API.Handlers;

/// <summary>
/// Resolves the authenticated Discord user and checks persisted membership and active guild premium before handler operations.
/// </summary>
internal static class ApiUserContext
{
    private const string SubjectClaimType = "sub";
    private const string NoStoreCacheControl = "no-store";
    private const string PremiumRequiredErrorCode = "PremiumRequired";

    /// <summary>
    /// Tries to read the authenticated Discord user identifier from the subject claim.
    /// </summary>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="discordUserId">Receives the discord user id result.</param>
    /// <returns>Whether the requested check or conversion succeeded.</returns>
    internal static bool TryGetDiscordUserId(HttpContext httpContext, out ulong discordUserId)
    {
        var userIdValue = httpContext.User.FindFirst(SubjectClaimType)?.Value;
        return ulong.TryParse(userIdValue, out discordUserId) && discordUserId != 0;
    }

    /// <summary>
    /// Checks the subject claim, persisted membership, and active guild premium, returning an HTTP access error when required.
    /// </summary>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="userRepository">The injected persistence contract used by this operation.</param>
    /// <param name="guildId">The guild id value for this operation.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    internal static async Task<(ulong DiscordUserId, IResult? Error)> RequireGuildAccessAsync(
        HttpContext httpContext,
        IMobileAppUserRepository userRepository,
        ulong guildId,
        CancellationToken cancellationToken
    )
    {
        if (!TryGetDiscordUserId(httpContext, out var discordUserId))
        {
            return (0, HttpResults.Unauthorized());
        }

        var guildRepository = httpContext.RequestServices.GetRequiredService<IGuildDataRepository>();
        var accessService = new GuildAccessService(userRepository, guildRepository);
        var access = await accessService.CheckAsync(discordUserId, guildId, cancellationToken);

        if (access == GuildAccessResult.Forbidden)
        {
            return (discordUserId, HttpResults.Forbid());
        }

        if (access == GuildAccessResult.PremiumRequired)
        {
            httpContext.Response.Headers.CacheControl = NoStoreCacheControl;
            return (discordUserId, HttpResults.Json(
                new { ErrorCode = PremiumRequiredErrorCode, ErrorMessage = "not premium member" },
                statusCode: StatusCodes.Status403Forbidden
            ));
        }

        return (discordUserId, null);
    }
}
