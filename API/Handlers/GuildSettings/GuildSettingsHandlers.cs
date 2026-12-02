using System.Text.Json;
using API.Mapping;
using API.Services.GuildSettings;
using DC_bot.BotControl;
using DC_bot.BotControl.Payloads;
using DC_bot.Interface.Service.Persistence.BotControl;
using DC_bot.Interface.Service.Persistence.Discovery;
using DC_bot.Interface.Service.Persistence.Guilds;
using DC_bot.Interface.Service.Persistence.MobileApps;
using DC_bot.Interface.Service.Persistence.MusicControl;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace API.Handlers.GuildSettings;

/// <summary>Authorizes settings reads and queues independently acknowledged preference updates.</summary>
public static class GuildSettingsHandlers
{
    /// <summary>Reads saved preferences together with fresh Discord management rights and role choices.</summary>
    public static async Task<IResult> GetAsync(
        HttpContext context,
        IMobileAppUserRepository userRepository,
        IGuildDataRepository guildRepository,
        IDiscoverySettingsRepository discoverySettingsRepository,
        IGuildMusicControlSettingsRepository controlSettingsRepository,
        DiscordGuildSettingsClient discordGuildSettingsClient,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)context.Items["guildId"]!;
        var (userId, error) = await ApiUserContext.RequireGuildAccessAsync(context, userRepository, guildId, cancellationToken);

        if (error is not null)
        {
            return error;
        }

        context.Response.Headers.CacheControl = "no-store";

        try
        {
            var access = await discordGuildSettingsClient.ReadAsync(guildId, userId, cancellationToken);
            var persistent = await guildRepository.GetTwentyFourSevenSettingsAsync(guildId, cancellationToken);
            var controls = await controlSettingsRepository.GetAsync(guildId, cancellationToken);
            var autoplay = await discoverySettingsRepository.GetAutoplayAsync(guildId, cancellationToken);
            return HttpResults.Ok(new
            {
                GuildName = access.Name,
                access.CanManage,
                access.Roles,
                Persistent = persistent.IsEnabled,
                Autoplay = autoplay,
                VoteSkip = controls.VoteSkipEnabled,
                DjRoleId = controls.DjRoleId?.ToString()
            });
        }
        catch (HttpRequestException exception)
        {
            return DiscordFailure(exception);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return HttpResults.Json(new { ErrorCode = "GuildSettingsUnavailable" },
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    /// <summary>Requires live Manage Guild and validates guild-local roles before accepting a durable command.</summary>
    public static async Task<IResult> UpdateAsync(
        HttpContext context,
        GuildSettingsCommandPayload request,
        IMobileAppUserRepository userRepository,
        IBotControlCommandsRepository commandRepository,
        DiscordGuildSettingsClient discordGuildSettingsClient,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)context.Items["guildId"]!;
        var (userId, error) = await ApiUserContext.RequireGuildAccessAsync(context, userRepository, guildId, cancellationToken);

        if (error is not null)
        {
            return error;
        }

        if (!request.IsWellFormed())
        {
            return HttpResults.BadRequest(new { ErrorCode = "InvalidGuildSettings" });
        }

        try
        {
            var access = await discordGuildSettingsClient.ReadAsync(guildId, userId, cancellationToken);

            if (!access.CanManage)
            {
                return HttpResults.Forbid();
            }

            if (request.Setting == "djRole"
                && request.RoleId is not null
                && !access.Roles.Any(role => role.Id == request.RoleId))
            {
                return HttpResults.BadRequest(new { ErrorCode = "UnknownGuildRole" });
            }

            var command = await commandRepository.EnqueueAsync(guildId, userId,
                BotControlCommandTypes.GuildSettings, JsonSerializer.Serialize(request), cancellationToken);
            return BotControlCommandHttpMapper.ToAccepted(command);
        }
        catch (HttpRequestException exception)
        {
            return DiscordFailure(exception);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return HttpResults.Json(new { ErrorCode = "GuildSettingsUnavailable" },
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    /// <summary>Preserves denied membership and reports unavailable Discord reads without exposing response details.</summary>
    private static IResult DiscordFailure(HttpRequestException exception)
    {
        return exception.StatusCode is System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.NotFound
            ? HttpResults.StatusCode(StatusCodes.Status403Forbidden)
            : HttpResults.Json(new { ErrorCode = "GuildSettingsUnavailable" }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}
