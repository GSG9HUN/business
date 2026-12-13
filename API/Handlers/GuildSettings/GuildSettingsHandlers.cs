using System.Text.Json;
using API.Mapping;
using DC_bot.BotControl;
using DC_bot.Interface.Service.Persistence.BotControl;
using DC_bot.Interface.Service.Persistence.MobileApps;
using MelodiasMario.Playback.Contracts.GuildSettings;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.Models;
using MelodiasMario.Playback.Core.MusicSettings.UseCases;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace API.Handlers.GuildSettings;

/// <summary>Authorizes settings reads and queues independently acknowledged preference updates.</summary>
public static class GuildSettingsHandlers
{
    /// <summary>Reads saved preferences together with fresh Discord management rights and role choices.</summary>
    public static async Task<IResult> GetAsync(
        HttpContext context,
        IMobileAppUserRepository userRepository,
        GetGuildSettingsUseCase getGuildSettingsUseCase,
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
            var snapshot = await getGuildSettingsUseCase.ExecuteAsync(guildId, userId, cancellationToken);
            return HttpResults.Ok(new GuildSettingsContract(snapshot.Access.Name, snapshot.Access.CanManage,
                snapshot.Access.Roles.Select(role => new GuildRoleContract(role.Id, role.Name)).ToArray(),
                snapshot.Persistent, snapshot.Autoplay, snapshot.Controls.VoteSkipEnabled, snapshot.Controls.DjRoleId?.ToString()));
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
        GuildSettingsChange request,
        IMobileAppUserRepository userRepository,
        IBotControlCommandsRepository commandRepository,
        IGuildSettingsAccess discordGuildSettingsClient,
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

            var errorCode = access.Validate(request);
            if (errorCode is not null)
            {
                return errorCode == "ManageGuildRequired" ? HttpResults.Forbid() : HttpResults.BadRequest(new { ErrorCode = errorCode });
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
