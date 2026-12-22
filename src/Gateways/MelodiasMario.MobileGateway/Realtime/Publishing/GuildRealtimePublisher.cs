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
    IdentityClient identity,
    IPlaybackCommandBridge bridge) : IGuildRealtimePublisher
{
    /// <inheritdoc/>
    public async Task<Func<CancellationToken, Task>> CaptureAsync(ulong guildId, long version, bool recoverAll, CancellationToken cancellationToken, long playbackVersion = 0, long queueVersion = 0)
    {
        var (audience, complete) = subscriptions.BeginCapture(guildId, recoverAll);
        var playback = audience.ContainsKey(RealtimeTopic.Playback)
            ? await snapshotProvider.GetPlaybackSnapshotAsync(guildId, cancellationToken)
            : null;
        var volume = audience.ContainsKey(RealtimeTopic.Volume) && playback is null
            ? await snapshotProvider.GetVolumePercentAsync(guildId, cancellationToken)
            : playback?.VolumePercent;
        var queue = audience.ContainsKey(RealtimeTopic.Queue)
            ? await snapshotProvider.GetQueueSnapshotAsync(guildId, cancellationToken)
            : null;
        var status = audience.ContainsKey(RealtimeTopic.BotStatus)
            ? await snapshotProvider.GetGuildBotStatusSnapshotAsync(guildId, cancellationToken)
            : null;

        var id = guildId.ToString();
        var now = DateTimeOffset.UtcNow;
        return async token =>
        {
            async Task SendAsync<T>(RealtimeTopic topic, string callback, T payload)
            {
                if (!audience.TryGetValue(topic, out var recipients))
                {
                    return;
                }

                RealtimeMetrics.Record(topic, callback, payload, recipients.Count);
                foreach (var group in recipients.GroupBy(recipient => recipient.UserId))
                {
                    var access = await identity.CheckGuildAccessAsync(group.Key, guildId, token);
                    if (access != GuildAccessStatus.Allowed)
                    {
                        continue;
                    }

                    var ids = group.Where(recipient => subscriptions.IsSubscribed(guildId, recipient.Id, group.Key, topic))
                        .Select(recipient => recipient.Id).ToArray();
                    if (ids.Length > 0)
                    {
                        await hubContext.Clients.Clients(ids).SendAsync(callback, payload, token);
                    }
                }
            }

            const string playbackEvent = MobileRealtimeEventNames.PlaybackSnapshotChanged;
            const string queueEvent = MobileRealtimeEventNames.QueueSnapshotChanged;
            const string statusEvent = MobileRealtimeEventNames.GuildBotStatusChanged;
            const string effectsEvent = MobileRealtimeEventNames.AudioEffectsSnapshotChanged;
            const string settingsEvent = MobileRealtimeEventNames.ServerSettingsChanged;

            if (playback is not null)
            {
                await SendAsync(RealtimeTopic.Playback, playbackEvent,
                    new PlaybackSnapshotEvent(
                        GuildId: id,
                        EventName: playbackEvent,
                        UpdatedAtUtc: now,
                        Snapshot: playback,
                        Version: version,
                        Reset: true,
                        StreamVersion: playbackVersion
                    )
                );
            }

            const string volumeEvent = MobileRealtimeEventNames.VolumeChanged;
            await SendAsync(RealtimeTopic.Volume, volumeEvent,
                new VolumeChangedEvent(id, volumeEvent, now, volume, version, Reset: true));

            if (queue is not null)
            {
                await SendAsync(RealtimeTopic.Queue, queueEvent,
                    new QueueSnapshotEvent(
                        GuildId: id,
                        EventName: queueEvent,
                        UpdatedAtUtc: now,
                        Snapshot: queue,
                        Version: version,
                        Reset: true,
                        StreamVersion: queueVersion
                    )
                );
            }

            if (status is not null)
            {
                await SendAsync(RealtimeTopic.BotStatus, statusEvent,
                    new GuildBotStatusEvent(id, statusEvent, now, status, version, Reset: true));
            }

            await SendAsync(RealtimeTopic.AudioEffects, effectsEvent,
                new AudioEffectsRealtimeEvent(id, effectsEvent, now, version, Reset: true));
            await SendAsync(RealtimeTopic.Settings, settingsEvent,
                new ServerSettingsRealtimeEvent(id, settingsEvent, now, version, Reset: true));
            complete();
        };
    }

    /// <inheritdoc/>
    public async Task PublishPlaybackAsync(ulong guildId, string eventName, long version, string? payloadJson, long? streamVersion, CancellationToken cancellationToken = default)
    {
        if (eventName == MobileRealtimeEventNames.VolumeChanged)
        {
            if (!subscriptions.HasSubscribers(guildId, RealtimeTopic.Volume))
            {
                return;
            }

            var volume = RealtimePayloadReader.ReadVolume(payloadJson);

            if (volume is null)
            {
                subscriptions.RequestSnapshot(guildId, RealtimeTopic.Volume);
                return;
            }

            var update = new VolumeChangedEvent(
                GuildId: guildId.ToString(),
                EventName: eventName,
                UpdatedAtUtc: DateTimeOffset.UtcNow,
                VolumePercent: volume,
                Version: version);

            await PublishGuildEventAsync(guildId, eventName, eventName, update, cancellationToken);
            return;
        }

        if (!subscriptions.HasSubscribers(guildId, RealtimeTopic.Playback))
        {
            return;
        }

        switch (eventName)
        {
            case MobileRealtimeEventNames.PlaybackPaused:
            case MobileRealtimeEventNames.PlaybackResumed:
            case MobileRealtimeEventNames.PlaybackPositionChanged:
            {
                var state = RealtimePayloadReader.ReadPlaybackState(guildId, eventName, version, streamVersion, payloadJson);

                if (state is null)
                {
                    subscriptions.RequestSnapshot(guildId, RealtimeTopic.Playback);
                    return;
                }

                await PublishGuildEventAsync(guildId, eventName, MobileRealtimeEventNames.PlaybackStateDelta, state, cancellationToken);
                return;
            }

            case MobileRealtimeEventNames.RepeatModeChanged:
            {
                var repeat = RealtimePayloadReader.ReadRepeatMode(guildId, version, streamVersion, payloadJson);

                if (repeat is null)
                {
                    subscriptions.RequestSnapshot(guildId, RealtimeTopic.Playback);
                    return;
                }

                await PublishGuildEventAsync(guildId, eventName, MobileRealtimeEventNames.RepeatModeDelta, repeat, cancellationToken);
                return;
            }
        }

        var snapshot = await snapshotProvider.GetPlaybackSnapshotAsync(guildId, cancellationToken);
        var fence = await bridge.PollAsync(guildId, null, cancellationToken);

        if (fence.GuildId != guildId || fence.Head != version || streamVersion is null || fence.PlaybackVersion != streamVersion)
        {
            subscriptions.RequestSnapshot(guildId, RealtimeTopic.Playback);
            return;
        }

        var updateSnapshot = new PlaybackSnapshotEvent(
            GuildId: guildId.ToString(),
            EventName: eventName,
            UpdatedAtUtc: DateTimeOffset.UtcNow,
            Snapshot: snapshot,
            Version: version,
            StreamVersion: streamVersion
        );

        await PublishGuildEventAsync(guildId, eventName, MobileRealtimeEventNames.PlaybackSnapshotChanged, updateSnapshot, cancellationToken);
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

    private async Task PublishGuildEventAsync<TPayload>(ulong guildId, string eventName, string genericEventName, TPayload payload, CancellationToken cancellationToken)
    {
        var topic = payload switch
        {
            PlaybackSnapshotEvent or PlaybackStateDeltaEvent or RepeatModeDeltaEvent => RealtimeTopic.Playback,

            VolumeChangedEvent => RealtimeTopic.Volume,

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

            if (payload is PlaybackStateDeltaEvent or RepeatModeDeltaEvent)
            {
                var connectionIds = subscriptions.ReadyPlaybackConnections(guildId, userId);

                if (connectionIds.Length > 0)
                {
                    await hubContext.Clients.Clients(connectionIds).SendAsync(genericEventName, payload, cancellationToken);
                }

                continue;
            }

            var group = MobileUpdateGroups.UserGuild(guildId, userId, topic);

            await hubContext.Clients.Group(group).SendAsync(genericEventName, payload, cancellationToken);
        }

        logger.LogInformation("Published guild realtime event. GuildId: {GuildId}, EventName: {EventName}, GenericEventName: {GenericEventName}, SubscriberCount: {SubscriberCount}", guildId, eventName, genericEventName, subscribedUserIds.Count);
    }
}
