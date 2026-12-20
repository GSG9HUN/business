using MelodiasMario.MobileGateway.Public.Realtime;
using MelodiasMario.MobileGateway.Public.Realtime.Events;
using MelodiasMario.MobileGateway.Public.Realtime.Listening;
using MelodiasMario.MobileGateway.Public.Realtime.Publishing.Interface;
using MelodiasMario.MobileGateway.Public.Realtime.Snapshots.Interface;
using Microsoft.AspNetCore.SignalR;

namespace MelodiasMario.MobileGateway.Realtime.Publishing;

public sealed class GuildRealtimePublisher(
    IHubContext<MobileUpdatesHub> hubContext,
    IRealtimeSnapshotProvider snapshotProvider,
    PlaybackSubscriptions subscriptions,
    ILogger<GuildRealtimePublisher> logger,
    IdentityClient identity) : IGuildRealtimePublisher
{
    public async Task<Func<CancellationToken, Task>> CaptureAsync(
        ulong guildId,
        CancellationToken cancellationToken)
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
            const string audioEffectsEvent = MobileRealtimeEventNames.AudioEffectsSnapshotChanged;
            const string serverSettingsEvent = MobileRealtimeEventNames.ServerSettingsChanged;

            await PublishGuildEventAsync(
                guildId,
                playbackEvent,
                playbackEvent,
                new PlaybackSnapshotEvent(id, playbackEvent, now, playback),
                token);

            await PublishGuildEventAsync(
                guildId,
                queueEvent,
                queueEvent,
                new QueueSnapshotEvent(id, queueEvent, now, queue),
                token);

            await PublishGuildEventAsync(
                guildId,
                statusEvent,
                statusEvent,
                new GuildBotStatusEvent(id, statusEvent, now, status),
                token);

            await PublishGuildEventAsync(
                guildId,
                audioEffectsEvent,
                audioEffectsEvent,
                new AudioEffectsRealtimeEvent(id, audioEffectsEvent, now),
                token);

            await PublishServerSettingsAsync(
                guildId,
                serverSettingsEvent,
                token
            );
        };
    }

    /// <inheritdoc/>
    public async Task PublishPlaybackAsync(ulong guildId, string eventName, CancellationToken cancellationToken = default)
    {
        var snapshot = await snapshotProvider.GetPlaybackSnapshotAsync(guildId, cancellationToken);
        var payload = new PlaybackSnapshotEvent(GuildId: guildId.ToString(), EventName: eventName, UpdatedAtUtc: DateTimeOffset.UtcNow, Snapshot: snapshot);
        await PublishGuildEventAsync(guildId, eventName, MobileRealtimeEventNames.PlaybackSnapshotChanged, payload, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task PublishQueueAsync(ulong guildId, string eventName, CancellationToken cancellationToken = default)
    {
        var snapshot = await snapshotProvider.GetQueueSnapshotAsync(guildId, cancellationToken);
        var payload = new QueueSnapshotEvent(GuildId: guildId.ToString(), EventName: eventName, UpdatedAtUtc: DateTimeOffset.UtcNow, Snapshot: snapshot);
        await PublishGuildEventAsync(guildId, eventName, MobileRealtimeEventNames.QueueSnapshotChanged, payload, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task PublishGuildBotStatusAsync(ulong guildId, string eventName, CancellationToken cancellationToken = default)
    {
        var snapshot = await snapshotProvider.GetGuildBotStatusSnapshotAsync(guildId, cancellationToken);
        var payload = new GuildBotStatusEvent(GuildId: guildId.ToString(), EventName: eventName, UpdatedAtUtc: DateTimeOffset.UtcNow, Snapshot: snapshot);
        await PublishGuildEventAsync(guildId, eventName, MobileRealtimeEventNames.GuildBotStatusChanged, payload, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task PublishAudioEffectsAsync(
        ulong guildId,
        string eventName,
        CancellationToken cancellationToken = default)
    {
        var payload = new AudioEffectsRealtimeEvent(
            GuildId: guildId.ToString(),
            EventName: eventName,
            UpdatedAtUtc: DateTimeOffset.UtcNow
        );

        await PublishGuildEventAsync(
            guildId,
            eventName,
            eventName,
            payload,
            cancellationToken
        );
    }

    /// <inheritdoc/>
    public Task PublishServerSettingsAsync(ulong guildId, string eventName, CancellationToken cancellationToken)
    {
        var payload = new ServerSettingsRealtimeEvent(
            GuildId: guildId.ToString(),
            EventName: eventName,
            UpdatedAtUtc: DateTimeOffset.UtcNow
        );

        return PublishGuildEventAsync(
            guildId,
            eventName,
            eventName,
            payload,
            cancellationToken
        );
    }

    private async Task PublishGuildEventAsync<TPayload>(
        ulong guildId,
        string eventName,
        string genericEventName,
        TPayload payload,
        CancellationToken cancellationToken)
    {
        var subscribedUserIds = subscriptions.Subscribers(guildId);

        foreach (var userId in subscribedUserIds)
        {
            var access = await identity.CheckGuildAccessAsync(userId, guildId, cancellationToken);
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
