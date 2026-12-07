using API.Errors;
using API.Mapping;
using API.Results;
using DC_bot.Interface.Service.Persistence.GuildBotStatus;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace API.Handlers.Guilds;

/// <summary>
/// Maps Identity memberships and Playback bot presence to the existing public guild responses.
/// </summary>
public static class GuildHandler
{
    public static async Task<IResult> Guilds(
        HttpContext httpContext,
        IGetGuildsUseCase getGuildsUseCase,
        IGuildBotStatusRepository guildBotStatusRepository,
        CancellationToken cancellationToken)
    {
        if (!ApiUserContext.TryGetDiscordUserId(httpContext, out var discordUserId))
        {
            return DomainToHttpMapper.ToHttpResult(
                ApiResult<object>.Fail(ApiErrorCode.Unauthorized, "Unauthorized Discord user."));
        }

        var guilds = await getGuildsUseCase.ExecuteAsync(discordUserId, cancellationToken);
        var guildIds = guilds.Select(guild => guild.GuildId).ToArray();
        var botStatuses = await guildBotStatusRepository.GetByGuildIdsAsync(guildIds, cancellationToken);

        var response = guilds.Select(guild =>
            GuildResponseMapper.MapGuild(guild, botStatuses.GetValueOrDefault(guild.GuildId)))
            .ToList();

        return DomainToHttpMapper.ToHttpResult(ApiResult<object>.Ok(response));
    }

    public static async Task<IResult> Guild(
        HttpContext httpContext,
        IGetGuildUseCase getGuildUseCase,
        IGuildBotStatusRepository guildBotStatusRepository,
        CancellationToken cancellationToken)
    {
        if (!ApiUserContext.TryGetDiscordUserId(httpContext, out var discordUserId))
        {
            return DomainToHttpMapper.ToHttpResult(
                ApiResult<object>.Fail(ApiErrorCode.Unauthorized, "Unauthorized Discord user."));
        }

        var guildId = (ulong)httpContext.Items["guildId"]!;
        var result = await getGuildUseCase.ExecuteAsync(discordUserId, guildId, cancellationToken);
        var error = ApiUserContext.ToGuildAccessError(httpContext, result.Status);

        if (error is not null)
        {
            return error;
        }

        var membership = result.Membership
            ?? throw new InvalidOperationException("Allowed guild lookup did not return a membership.");

        var botStatuses = await guildBotStatusRepository.GetByGuildIdsAsync(
            new[] { guildId },
            cancellationToken);

        return HttpResults.Ok(GuildResponseMapper.MapGuild(membership, botStatuses.GetValueOrDefault(guildId)));
    }
}
