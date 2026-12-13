using API.Realtime.Events;
using API.Realtime.Publishing.Interface;
using DC_bot.BotControl;
using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using Microsoft.AspNetCore.SignalR;

namespace API.Realtime.Publishing;

/// <summary>
/// Publishes command progress to the requesting user&apos;s guild group and its generic update event.
/// </summary>
/// <param name="hubContext">The injected hub context dependency.</param>
/// <param name="access">Rechecks entitlement on every transition.</param>
/// <param name="logger">The logger for lifecycle and failure diagnostics.</param>
public class BotControlRealtimePublisher(
    IHubContext<MobileUpdatesHub> hubContext,
    ICheckGuildAccessUseCase access,
    ILogger<BotControlRealtimePublisher> logger) : IBotControlRealtimePublisher
{

    /// <summary>
    /// Sends command progress to its owner&apos;s guild group and emits the generic command event when different.
    /// </summary>
    /// <param name="command">The command value for this operation.</param>
    /// <param name="eventName">The event name value for this operation.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>A task that completes when the operation and its required side effects finish.</returns>
    public async Task PublishCommandAsync(
        BotControlCommandRecord command,
        string eventName,
        CancellationToken cancellationToken = default)
    {
        if (await access.ExecuteAsync(command.UserId, command.GuildId, cancellationToken) != GuildAccessStatus.Allowed)
        {
            return;
        }

        var payload = new BotControlCommandEvent(CommandId: command.CommandId, GuildId: command.GuildId.ToString(), UserId: command.UserId.ToString(), Type: command.Type, State: command.State.ToString(), ErrorMessage: command.ErrorMessage, ResultJson: command.ResultJson, CreatedAtUtc: command.CreatedAtUtc, ClaimedAtUtc: command.ClaimedAtUtc, CompletedAtUtc: command.CompletedAtUtc);
        var group = MobileUpdateGroups.UserGuild(command.GuildId, command.UserId);
        await hubContext.Clients.Group(group)
            .SendAsync(eventName, payload, cancellationToken);

        if (eventName != MobileRealtimeEventNames.BotControlCommandUpdated)
        {
            await hubContext.Clients.Group(group)
                .SendAsync(MobileRealtimeEventNames.BotControlCommandUpdated, payload, cancellationToken);
        }

        logger.LogInformation("Published bot control realtime event. CommandId: {CommandId}, EventName: {EventName}, GuildId: {GuildId}, UserId: {UserId}", command.CommandId, eventName, command.GuildId, command.UserId);
    }
}
