using API.Errors;
using API.Mapping;
using API.Results;
using HttpResults = Microsoft.AspNetCore.Http.Results;
using MelodiasMario.Application.Guilds.Queries;
using MelodiasMario.Interface.Service.Persistence.MobileApps;

namespace API.Handlers.Guilds;

/// <summary>
/// Builds guild HTTP responses from the authenticated user&apos;s memberships and bot status.
/// </summary>
public static class GuildHandler
{
    /// <summary>
    /// Returns the authenticated user&apos;s guilds with their persisted bot presence.
    /// </summary>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="guildQueryService">Assembles visible guild projections.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> Guilds(HttpContext httpContext,
        GuildQueryService guildQueryService,
        CancellationToken cancellationToken)
    {
        ApiResult<object> result;

        var hasDiscordUser = ApiUserContext.TryGetDiscordUserId(httpContext, out var discordUserId);

        if (!hasDiscordUser)
        {
            result = ApiResult<object>.Fail(ApiErrorCode.Unauthorized, "Unauthorized Discord user.");
            return DomainToHttpMapper.ToHttpResult(result);
        }

        var guilds = await guildQueryService.ListAsync(discordUserId, cancellationToken);
        var response = guilds.Select(summary => GuildResponseMapper.MapGuild(summary.Guild, summary.BotStatus))
            .ToList();
        result = ApiResult<object>.Ok(response);
        return DomainToHttpMapper.ToHttpResult(result);
    }

    /// <summary>
    /// Returns a single guild visible to the authenticated user or an HTTP access error.
    /// </summary>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="guildQueryService">Assembles visible guild projections.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    /// <param name="repository">Checks persisted guild membership at the HTTP access boundary.</param>
    public static async Task<IResult> Guild(
        HttpContext httpContext,
        GuildQueryService guildQueryService,
        IMobileAppUserRepository repository,
        CancellationToken cancellationToken
    )
    {
        var hasDiscordUser = ApiUserContext.TryGetDiscordUserId(httpContext, out var discordUserId);

        if (!hasDiscordUser)
        {
            return DomainToHttpMapper.ToHttpResult(ApiResult<object>.Fail(ApiErrorCode.Unauthorized, "Unauthorized Discord user."));
        }

        var guildId = (ulong)httpContext.Items["guildId"]!;
        var guild = await guildQueryService.GetMembershipAsync(discordUserId, guildId, cancellationToken);

        if (guild is null)
        {
            return HttpResults.NotFound(new { ErrorMessage = "Guild not found." });
        }

        var (_, accessError) = await ApiUserContext.RequireGuildAccessAsync(
            httpContext, repository, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var summary = await guildQueryService.GetSummaryAsync(guild, cancellationToken);
        return HttpResults.Ok(GuildResponseMapper.MapGuild(summary.Guild, summary.BotStatus));
    }
}
