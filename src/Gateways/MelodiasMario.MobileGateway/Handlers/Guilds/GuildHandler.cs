using MelodiasMario.MobileGateway.Mapping;
using MelodiasMario.MobileGateway.Public.Errors;
using MelodiasMario.MobileGateway.Public.Mapping;
using MelodiasMario.MobileGateway.Public.Results;
using MelodiasMario.MobileGateway.Services.Playback;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Handlers.Guilds;

/// <summary>Combines authorized Identity guild data with Playback presence.</summary>
public static class GuildHandler
{
    /// <summary>Lists guilds with the latest known bot status.</summary>
    public static async Task<IResult> Guilds(
        HttpContext httpContext,
        IdentityClient identity,
        PlaybackOwnerClient playback,
        CancellationToken cancellationToken)
    {
        if (!ApiUserContext.TryGetDiscordUserId(httpContext, out var discordUserId))
        {
            return DomainToHttpMapper.ToHttpError(ApiErrorCode.Unauthorized, "Unauthorized Discord user.");
        }

        var guilds = await identity.GetGuildsAsync(discordUserId, cancellationToken);
        var guildIds = guilds.Select(guild => guild.GuildId).ToArray();
        var botStatuses = await playback.GetByGuildIdsAsync(guildIds, cancellationToken);

        var response = guilds.Select(guild =>
            GuildResponseMapper.MapGuild(guild, botStatuses.GetValueOrDefault(guild.GuildId)))
            .ToList();

        return DomainToHttpMapper.ToHttpResult(ApiResult<object>.Ok(response));
    }

    /// <summary>Returns details for one accessible guild.</summary>
    public static async Task<IResult> Guild(
        HttpContext httpContext,
        IdentityClient identity,
        PlaybackOwnerClient playback,
        CancellationToken cancellationToken)
    {
        if (!ApiUserContext.TryGetDiscordUserId(httpContext, out var discordUserId))
        {
            return DomainToHttpMapper.ToHttpError(ApiErrorCode.Unauthorized, "Unauthorized Discord user.");
        }

        var guildId = (ulong)httpContext.Items["guildId"]!;
        var result = await identity.GetGuildAsync(discordUserId, guildId, cancellationToken);
        var error = ApiUserContext.ToGuildAccessError(httpContext, result.Status);

        if (error is not null)
        {
            return error;
        }

        var membership = result.Membership
            ?? throw new InvalidOperationException("Allowed guild lookup did not return a membership.");

        var botStatuses = await playback.GetByGuildIdsAsync(
            new[] { guildId },
            cancellationToken);

        return HttpResults.Ok(GuildResponseMapper.MapGuild(membership, botStatuses.GetValueOrDefault(guildId)));
    }
}
