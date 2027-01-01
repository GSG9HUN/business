using System.Net;
using System.Text.Json;
using MelodiasMario.MobileGateway.Constants;
using MelodiasMario.MobileGateway.Handlers;
using HttpConstants = MelodiasMario.InternalHttp.Constants.AppConstants;

namespace MelodiasMario.MobileGateway.Services.Playback;

/// <summary>Validates mobile command keys and maps owner responses to HTTP errors.</summary>
public sealed class MobileCommandClient(IPlaybackCommandBridge bridge, IHttpContextAccessor accessor)
{
    public Task<BotCommandContract> EnqueueAsync(
        ulong guildId, ulong userId, string type, CancellationToken cancellationToken) =>
        EnqueueAsync(guildId, userId, type, null, cancellationToken);

    public async Task<BotCommandContract> EnqueueAsync(
        ulong guildId, ulong userId, string type, string? payloadJson, CancellationToken cancellationToken)
    {
        var request = accessor.HttpContext!.Request;
        string? key = null;
        if (request.Headers.TryGetValue(IdempotencyKeys.Header, out var keys))
        {
            if (keys.Count != HttpConstants.SingleValueCount || string.IsNullOrWhiteSpace(keys[0])
                || keys[0]!.Length > IdempotencyKeys.MaximumLength
                || keys[0]!.Any(char.IsControl))
            {
                throw new BadHttpRequestException("Invalid command key.");
            }

            key = keys[0];
        }

        var command = await SendAsync(() => bridge.SubmitAsync(
            new SubmitBotCommand(guildId, userId, type, payloadJson, key), cancellationToken), cancellationToken);
        if (command.GuildId != guildId || command.UserId != userId
            || command.Type != type)
        {
            throw new BadHttpRequestException("Mismatched command response.", StatusCodes.Status502BadGateway);
        }

        return command;
    }

    public async Task<BotCommandContract?> GetByCommandIdAsync(string commandId, CancellationToken cancellationToken)
    {
        if (!ApiUserContext.TryGetDiscordUserId(accessor.HttpContext!, out var userId))
        {
            throw new BadHttpRequestException("Invalid subject.", StatusCodes.Status401Unauthorized);
        }

        var result = await SendAsync(() => bridge.StatusAsync(commandId, userId, cancellationToken), cancellationToken);
        return result?.UserId == userId && result.CommandId == commandId ? result : null;
    }

    private static async Task<T> SendAsync<T>(Func<Task<T>> send, CancellationToken cancellationToken)
    {
        try
        {
            return await send();
        }
        catch (Exception ex) when (ex is HttpRequestException { StatusCode: HttpStatusCode.Forbidden })
        {
            throw new BadHttpRequestException("Command access denied.", StatusCodes.Status403Forbidden);
        }
        catch (Exception ex) when (ex is HttpRequestException { StatusCode: HttpStatusCode.Conflict })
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
