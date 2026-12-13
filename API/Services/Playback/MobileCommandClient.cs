using System.Net;
using System.Text.Json;
using API.Handlers;
using DC_bot.Interface.Service.Persistence.BotControl;
using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;
using MelodiasMario.Playback.Contracts.BotCommands.V1;

namespace API.Services.Playback;

/// <summary>Exposes only submission and owner-scoped polling to public handlers.</summary>
public sealed class MobileCommandClient(IPlaybackCommandBridge bridge, IHttpContextAccessor accessor) : IBotCommandClient
{
    public Task<BotControlCommandRecord> EnqueueAsync(
        ulong guildId, ulong userId, string type, CancellationToken cancellationToken) =>
        EnqueueAsync(guildId, userId, type, null, cancellationToken);

    public async Task<BotControlCommandRecord> EnqueueAsync(
        ulong guildId, ulong userId, string type, string? payloadJson, CancellationToken cancellationToken)
    {
        var request = accessor.HttpContext!.Request;
        string? key = null;
        if (request.Headers.TryGetValue("Idempotency-Key", out var keys))
        {
            if (keys.Count != 1 || string.IsNullOrWhiteSpace(keys[0]) || keys[0]!.Length > 128 || keys[0]!.Any(char.IsControl))
            {
                throw new BadHttpRequestException("Invalid command key.");
            }

            key = keys[0];
        }

        var command = await SendAsync(() => bridge.SubmitAsync(
            new SubmitBotCommand(guildId, userId, type, payloadJson, key), cancellationToken), cancellationToken);
        if (command.GuildId != guildId || command.UserId != userId || command.Type != type)
        {
            throw new BadHttpRequestException("Mismatched command response.", StatusCodes.Status502BadGateway);
        }

        return Map(command);
    }

    public async Task<BotControlCommandRecord?> GetByCommandIdAsync(string commandId, CancellationToken cancellationToken)
    {
        if (!ApiUserContext.TryGetDiscordUserId(accessor.HttpContext!, out var userId))
        {
            throw new BadHttpRequestException("Invalid subject.", StatusCodes.Status401Unauthorized);
        }

        var result = await SendAsync(() => bridge.StatusAsync(commandId, userId, cancellationToken), cancellationToken);
        return result?.UserId == userId && result.CommandId == commandId ? Map(result) : null;
    }

    internal static BotControlCommandRecord Map(BotCommandContract item) =>
        new(item.CommandId, item.GuildId, item.UserId, item.Type, Enum.Parse<BotControlCommandState>(item.State),
            null, item.ErrorMessage, item.CreatedAtUtc, item.ClaimedAtUtc, item.CompletedAtUtc, item.ResultJson);

    private static async Task<T> SendAsync<T>(Func<Task<T>> send, CancellationToken cancellationToken)
    {
        try
        {
            return await send();
        }
        catch (Exception ex) when (ex is CommandAccessDeniedException or HttpRequestException { StatusCode: HttpStatusCode.Forbidden })
        {
            throw new BadHttpRequestException("Command access denied.", StatusCodes.Status403Forbidden);
        }
        catch (Exception ex) when (ex is CommandKeyConflictException or HttpRequestException { StatusCode: HttpStatusCode.Conflict })
        {
            throw new BadHttpRequestException("Command key conflict.", StatusCodes.Status409Conflict);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested
            && ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            throw new BadHttpRequestException("Playback unavailable.", StatusCodes.Status503ServiceUnavailable);
        }
    }
}
