using API.Realtime.Events;
using API.Realtime.Publishing.Interface;
using API.Realtime.Snapshots.Interface;
using DC_bot.BotControl;
using DC_bot.Interface.Service.Persistence.MobileApps;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using Microsoft.AspNetCore.SignalR;

namespace API.Realtime.Publishing;

/// <summary>
/// Publishes current snapshots to persisted subscribers whose guild access is still authorized.
/// </summary>
/// <param name="hubContext">The injected hub context dependency.</param>
/// <param name="snapshotProvider">The injected snapshot provider dependency.</param>
/// <param name="mobileRealtimeMembershipRepository">The injected persistence contract used by this operation.</param>
/// <param name="logger">The logger for lifecycle and failure diagnostics.</param>
/// <param name="checkGuildAccessUseCase">Rechecks current Identity membership and entitlement.</param>
public sealed class GuildRealtimePublisher(
    IHubContext<MobileUpdatesHub> hubContext,
    IRealtimeSnapshotProvider snapshotProvider,
    IMobileRealtimeMembershipRepository mobileRealtimeMembershipRepository,
    ILogger<GuildRealtimePublisher> logger,
    ICheckGuildAccessUseCase checkGuildAccessUseCase) : IGuildRealtimePublisher
{

    public async Task<Func<CancellationToken, Task>> CaptureAsync(ulong guildId, CancellationToken cancellationToken)
    {
        var id = guildId.ToString();
        var playback = await snapshotProvider.GetPlaybackSnapshotAsync(guildId, cancellationToken);
        var queue = await snapshotProvider.GetQueueSnapshotAsync(guildId, cancellationToken);
        var status = await snapshotProvider.GetGuildBotStatusSnapshotAsync(guildId, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        return async token =>
        {
            const string playbackEvent = MobileRealtimeEventNames.PlaybackSnapshotChanged;
            const string queueEvent = MobileRealtimeEventNames.QueueSnapshotChanged;
            const string statusEvent = MobileRealtimeEventNames.GuildBotStatusChanged;
            await PublishGuildEventAsync(guildId, playbackEvent, playbackEvent,
                new PlaybackSnapshotEvent(id, playbackEvent, now, playback), token);
            await PublishGuildEventAsync(guildId, queueEvent, queueEvent,
                new QueueSnapshotEvent(id, queueEvent, now, queue), token);
            await PublishGuildEventAsync(guildId, statusEvent, statusEvent,
                new GuildBotStatusEvent(id, statusEvent, now, status), token);
        };
    }

    /// <summary>
    /// Reads and publishes the current playback snapshot to authorized guild subscribers.
    /// </summary>
    /// <param name="guildId">The guild id value for this operation.</param>
    /// <param name="eventName">The event name value for this operation.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>A task that completes when the operation and its required side effects finish.</returns>
    public async Task PublishPlaybackAsync(ulong guildId, string eventName, CancellationToken cancellationToken = default)
    {
        var snapshot = await snapshotProvider.GetPlaybackSnapshotAsync(guildId, cancellationToken);
        var payload = new PlaybackSnapshotEvent(GuildId: guildId.ToString(), EventName: eventName, UpdatedAtUtc: DateTimeOffset.UtcNow, Snapshot: snapshot);
        await PublishGuildEventAsync(guildId, eventName, MobileRealtimeEventNames.PlaybackSnapshotChanged, payload, cancellationToken);
    }

    /// <summary>
    /// Reads and publishes the current queue snapshot to authorized guild subscribers.
    /// </summary>
    /// <param name="guildId">The guild id value for this operation.</param>
    /// <param name="eventName">The event name value for this operation.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>A task that completes when the operation and its required side effects finish.</returns>
    public async Task PublishQueueAsync(ulong guildId, string eventName, CancellationToken cancellationToken = default)
    {
        var snapshot = await snapshotProvider.GetQueueSnapshotAsync(guildId, cancellationToken);
        var payload = new QueueSnapshotEvent(GuildId: guildId.ToString(), EventName: eventName, UpdatedAtUtc: DateTimeOffset.UtcNow, Snapshot: snapshot);
        await PublishGuildEventAsync(guildId, eventName, MobileRealtimeEventNames.QueueSnapshotChanged, payload, cancellationToken);
    }

    /// <summary>
    /// Reads and publishes the current bot presence snapshot to authorized guild subscribers.
    /// </summary>
    /// <param name="guildId">The guild id value for this operation.</param>
    /// <param name="eventName">The event name value for this operation.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>A task that completes when the operation and its required side effects finish.</returns>
    public async Task PublishGuildBotStatusAsync(ulong guildId, string eventName, CancellationToken cancellationToken = default)
    {
        var snapshot = await snapshotProvider.GetGuildBotStatusSnapshotAsync(guildId, cancellationToken);
        var payload = new GuildBotStatusEvent(GuildId: guildId.ToString(), EventName: eventName, UpdatedAtUtc: DateTimeOffset.UtcNow, Snapshot: snapshot);
        await PublishGuildEventAsync(guildId, eventName, MobileRealtimeEventNames.GuildBotStatusChanged, payload, cancellationToken);
    }

    /// <summary>
    /// Sends a typed guild payload and its generic event alias to currently authorized subscribers.
    /// </summary>
    /// <param name="guildId">The guild id value for this operation.</param>
    /// <param name="eventName">The event name value for this operation.</param>
    /// <param name="genericEventName">The generic event name value for this operation.</param>
    /// <param name="payload">The payload value for this operation.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>A task that completes when the operation and its required side effects finish.</returns>
    private async Task PublishGuildEventAsync<TPayload>(
        ulong guildId,
        string eventName,
        string genericEventName,
        TPayload payload,
        CancellationToken cancellationToken)
    {
        var subscribedUserIds = await mobileRealtimeMembershipRepository.GetAuthorizedSubscribedUserIdsAsync(guildId, cancellationToken);

        foreach (var userId in subscribedUserIds)
        {
            var access = await checkGuildAccessUseCase.ExecuteAsync(userId, guildId, cancellationToken);
            if (access != GuildAccessStatus.Allowed)
            {
                continue;
            }

            var group = MobileUpdateGroups.UserGuild(guildId, userId);
            await hubContext.Clients.Group(group)
                .SendAsync(eventName, payload, cancellationToken);

            if (eventName != genericEventName)
            {
                await hubContext.Clients.Group(group)
                    .SendAsync(genericEventName, payload, cancellationToken);
            }
        }

        logger.LogInformation("Published guild realtime event. GuildId: {GuildId}, EventName: {EventName}, GenericEventName: {GenericEventName}, SubscriberCount: {SubscriberCount}", guildId, eventName, genericEventName, subscribedUserIds.Count);
    }
}
