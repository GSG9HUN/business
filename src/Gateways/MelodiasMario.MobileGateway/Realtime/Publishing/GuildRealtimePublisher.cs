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
        long version,
        CancellationToken cancellationToken)
    {
        var id = guildId.ToString();
        var playback = subscriptions.HasSubscribers(guildId, RealtimeTopic.Playback)
            ? await snapshotProvider.GetPlaybackSnapshotAsync(guildId, cancellationToken)
            : null;
        var queue = subscriptions.HasSubscribers(guildId, RealtimeTopic.Queue)
            ? await snapshotProvider.GetQueueSnapshotAsync(guildId, cancellationToken)
            : null;
        var status = subscriptions.HasSubscribers(guildId, RealtimeTopic.BotStatus)
            ? await snapshotProvider.GetGuildBotStatusSnapshotAsync(guildId, cancellationToken)
            : null;

        var now = DateTimeOffset.UtcNow;

        return async token =>
        {
            const string playbackEvent = MobileRealtimeEventNames.PlaybackSnapshotChanged;
            const string queueEvent = MobileRealtimeEventNames.QueueSnapshotChanged;
            const string statusEvent = MobileRealtimeEventNames.GuildBotStatusChanged;
            const string audioEffectsEvent = MobileRealtimeEventNames.AudioEffectsSnapshotChanged;
            const string serverSettingsEvent = MobileRealtimeEventNames.ServerSettingsChanged;

            if (playback is not null)
            {
                await PublishGuildEventAsync(
                    guildId,
                    playbackEvent,
                    playbackEvent,
                    new PlaybackSnapshotEvent(id, playbackEvent, now, playback, version, Reset: true),
                    token);
            }

            if (queue is not null)
            {
                await PublishGuildEventAsync(
                    guildId,
                    queueEvent,
                    queueEvent,
                    new QueueSnapshotEvent(id, queueEvent, now, queue, version, Reset: true),
                    token);
            }

            if (status is not null)
            {
                await PublishGuildEventAsync(
                    guildId,
                    statusEvent,
                    statusEvent,
                    new GuildBotStatusEvent(id, statusEvent, now, status, version, Reset: true),
                    token);
            }

            await PublishGuildEventAsync(
                guildId,
                audioEffectsEvent,
                audioEffectsEvent,
                new AudioEffectsRealtimeEvent(id, audioEffectsEvent, now, version, Reset: true),
                token);

            await PublishGuildEventAsync(
                guildId,
                serverSettingsEvent,
                serverSettingsEvent,
                new ServerSettingsRealtimeEvent(id, serverSettingsEvent, now, version, Reset: true),
                token
            );
        };
    }

    /// <inheritdoc/>
    public async Task PublishPlaybackAsync(ulong guildId, string eventName, long version, CancellationToken cancellationToken = default)
    {
        if (!subscriptions.HasSubscribers(guildId, RealtimeTopic.Playback))
        {
            return;
        }

        var snapshot = await snapshotProvider.GetPlaybackSnapshotAsync(guildId, cancellationToken);
        var payload = new PlaybackSnapshotEvent(GuildId: guildId.ToString(), EventName: eventName, UpdatedAtUtc: DateTimeOffset.UtcNow, Snapshot: snapshot, Version: version);
        await PublishGuildEventAsync(guildId, eventName, MobileRealtimeEventNames.PlaybackSnapshotChanged, payload, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task PublishQueueAsync(ulong guildId, string eventName, long version, CancellationToken cancellationToken = default)
    {
        if (!subscriptions.HasSubscribers(guildId, RealtimeTopic.Queue))
        {
            return;
        }

        var snapshot = await snapshotProvider.GetQueueSnapshotAsync(guildId, cancellationToken);
        var payload = new QueueSnapshotEvent(GuildId: guildId.ToString(), EventName: eventName, UpdatedAtUtc: DateTimeOffset.UtcNow, Snapshot: snapshot, Version: version);
        await PublishGuildEventAsync(guildId, eventName, MobileRealtimeEventNames.QueueSnapshotChanged, payload, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task PublishGuildBotStatusAsync(ulong guildId, string eventName, long version, CancellationToken cancellationToken = default)
    {
        if (!subscriptions.HasSubscribers(guildId, RealtimeTopic.BotStatus))
        {
            return;
        }

        var snapshot = await snapshotProvider.GetGuildBotStatusSnapshotAsync(guildId, cancellationToken);
        var payload = new GuildBotStatusEvent(GuildId: guildId.ToString(), EventName: eventName, UpdatedAtUtc: DateTimeOffset.UtcNow, Snapshot: snapshot, Version: version);
        await PublishGuildEventAsync(guildId, eventName, MobileRealtimeEventNames.GuildBotStatusChanged, payload, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task PublishAudioEffectsAsync(
        ulong guildId,
        string eventName,
        long version,
        CancellationToken cancellationToken = default)
    {
        var payload = new AudioEffectsRealtimeEvent(
            GuildId: guildId.ToString(),
            EventName: eventName,
            UpdatedAtUtc: DateTimeOffset.UtcNow,
            Version: version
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
    public Task PublishServerSettingsAsync(ulong guildId, string eventName, long version, CancellationToken cancellationToken)
    {
        var payload = new ServerSettingsRealtimeEvent(
            GuildId: guildId.ToString(),
            EventName: eventName,
            UpdatedAtUtc: DateTimeOffset.UtcNow,
            Version: version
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
        var topic = payload switch
        {
            PlaybackSnapshotEvent => RealtimeTopic.Playback,
            QueueSnapshotEvent => RealtimeTopic.Queue,
            GuildBotStatusEvent => RealtimeTopic.BotStatus,
            AudioEffectsRealtimeEvent => RealtimeTopic.AudioEffects,
            ServerSettingsRealtimeEvent => RealtimeTopic.Settings,
            _ => throw new InvalidOperationException("Unsupported guild payload.")
        };
        if (RealtimeMetrics.Enabled)
        {
            RealtimeMetrics.Record(topic, eventName, payload, subscriptions.ConnectionCount(guildId, topic));
        }

        var subscribedUserIds = subscriptions.Subscribers(guildId, topic);

        foreach (var userId in subscribedUserIds)
        {
            var access = await identity.CheckGuildAccessAsync(userId, guildId, cancellationToken);
            if (access != GuildAccessStatus.Allowed)
            {
                continue;
            }

            var group = MobileUpdateGroups.UserGuild(guildId, userId, topic);
            await hubContext.Clients.Group(group)
                .SendAsync(genericEventName, payload, cancellationToken);
        }

        logger.LogInformation("Published guild realtime event. GuildId: {GuildId}, EventName: {EventName}, GenericEventName: {GenericEventName}, SubscriberCount: {SubscriberCount}", guildId, eventName, genericEventName, subscribedUserIds.Count);
    }
}
