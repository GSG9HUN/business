using MelodiasMario.MobileGateway.Public.Realtime;
using MelodiasMario.MobileGateway.Public.Realtime.Events;
using MelodiasMario.MobileGateway.Public.Realtime.Listening;
using Microsoft.AspNetCore.SignalR;

namespace MelodiasMario.MobileGateway.Realtime.Publishing;

public class BotControlRealtimePublisher(
    IHubContext<MobileUpdatesHub> hubContext,
    IdentityClient identity,
    PlaybackSubscriptions subscriptions,
    ILogger<BotControlRealtimePublisher> logger)
{
    public async Task PublishCommandAsync(
        BotCommandContract command,
        string eventName,
        CancellationToken cancellationToken = default)
    {
        if (await identity.CheckGuildAccessAsync(command.UserId, command.GuildId, cancellationToken) != GuildAccessStatus.Allowed)
        {
            return;
        }

        var payload = new BotControlCommandEvent(
            CommandId: command.CommandId,
            GuildId: command.GuildId.ToString(),
            UserId: command.UserId.ToString(),
            Type: command.Type,
            State: command.State,
            ErrorMessage: command.ErrorMessage,
            ResultJson: command.ResultJson,
            CreatedAtUtc: command.CreatedAtUtc,
            ClaimedAtUtc: command.ClaimedAtUtc,
            CompletedAtUtc: command.CompletedAtUtc,
            EventName: eventName);

        if (RealtimeMetrics.Enabled)
        {
            RealtimeMetrics.Record(RealtimeTopic.Commands, eventName, payload,
                subscriptions.ConnectionCount(command.GuildId, RealtimeTopic.Commands, command.UserId));
        }

        var group = MobileUpdateGroups.UserGuild(command.GuildId, command.UserId);

        await hubContext.Clients.Group(group).SendAsync(eventName, payload, cancellationToken);

        logger.LogInformation("Published bot control realtime event. CommandId: {CommandId}, EventName: {EventName}, GuildId: {GuildId}, UserId: {UserId}", command.CommandId, eventName, command.GuildId, command.UserId);
    }
}
