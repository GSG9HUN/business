using MelodiasMario.MobileGateway.Public.Realtime;
using MelodiasMario.MobileGateway.Public.Realtime.Events;
using MelodiasMario.MobileGateway.Public.Realtime.Listening;
using MelodiasMario.MobileGateway.Public.Realtime.Publishing.Interface;
using MelodiasMario.MobileGateway.Public.Realtime.Snapshots.Interface;
using MelodiasMario.Playback.Contracts.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace MelodiasMario.MobileGateway.Realtime.Publishing;

/// <summary>
/// Implements guild-scoped realtime snapshot and change notification publication.
/// </summary>
/// <param name="hubContext">The SignalR hub context.</param>
/// <param name="snapshotProvider">The realtime snapshot provider.</param>
/// <param name="subscriptions">The playback subscriptions.</param>
/// <param name="logger">The logger.</param>
/// <param name="identity">The identity client.</param>
/// <param name="bridge">The playback command bridge.</param>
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
        var queueSubscriptions = subscriptions.QueueRecipients(guildId);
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
                        .Select(recipient => recipient.Id)
                        .Where(identifier => topic != RealtimeTopic.Queue
                            || (queueSubscriptions.TryGetValue(identifier, out var lease) && subscriptions.IsCurrent(guildId, identifier, lease)))
                        .ToArray();

                    if (ids.Length > 0)
                    {
                        await hubContext.Clients.Clients(ids).SendAsync(callback, payload, token);
                        if (payload is not QueueSnapshotEvent baseline)
                        {
                            continue;
                        }

                        foreach (var connection in ids)
                        {
                            queueSubscriptions[connection].Published = baseline;
                        }
                    }
                }
            }

            const string playbackEvent = RealtimeCallbackNames.PlaybackSnapshotChanged;
            const string queueEvent = RealtimeCallbackNames.QueueSnapshotChanged;
            const string statusEvent = RealtimeCallbackNames.GuildBotStatusChanged;
            const string effectsEvent = RealtimeCallbackNames.AudioEffectsSnapshotChanged;
            const string settingsEvent = RealtimeCallbackNames.ServerSettingsChanged;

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

            const string volumeEvent = RealtimeCallbackNames.VolumeChanged;
            await SendAsync(RealtimeTopic.Volume, volumeEvent, new VolumeChangedEvent(id, volumeEvent, now, volume, version, Reset: true));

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
                await SendAsync(RealtimeTopic.BotStatus, statusEvent, new GuildBotStatusEvent(id, statusEvent, now, status, version, Reset: true));
            }

            await SendAsync(RealtimeTopic.AudioEffects, effectsEvent, new AudioEffectsRealtimeEvent(id, effectsEvent, now, version, Reset: true));
            await SendAsync(RealtimeTopic.Settings, settingsEvent, new ServerSettingsRealtimeEvent(id, settingsEvent, now, version, Reset: true));
            complete();
        };
    }

    /// <inheritdoc/>
    public async Task PublishPlaybackAsync(
        ulong guildId,
        string eventName,
        long version,
        string? payloadJson,
        long? streamVersion,
        string? originOperationId,
        CancellationToken cancellationToken = default
    )
    {
        if (eventName == RealtimeCallbackNames.VolumeChanged)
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
                Version: version,
                OriginOperationId: originOperationId
            );
            await PublishGuildEventAsync(guildId, eventName, eventName, update, cancellationToken);
            return;
        }

        if (!subscriptions.HasSubscribers(guildId, RealtimeTopic.Playback))
        {
            return;
        }

        switch (eventName)
        {
            case PlaybackDeltaSources.PlaybackPaused:
            case PlaybackDeltaSources.PlaybackResumed:
            case PlaybackDeltaSources.PlaybackRestarted
                when payloadJson is not null:
            case PlaybackDeltaSources.PlaybackPositionChanged:
                var state = RealtimePayloadReader.ReadPlaybackState(guildId, eventName, version, streamVersion, payloadJson);

                if (state is null)
                {
                    subscriptions.RequestSnapshot(guildId, RealtimeTopic.Playback);
                    return;
                }

                await PublishGuildEventAsync(
                    guildId,
                    eventName,
                    RealtimeCallbackNames.PlaybackStateDelta,
                    state with
                    {
                        OriginOperationId = originOperationId
                    },
                    cancellationToken
                );
                return;

            case PlaybackDeltaSources.RepeatModeChanged:
                var repeat = RealtimePayloadReader.ReadRepeatMode(guildId, version, streamVersion, payloadJson);

                if (repeat is null)
                {
                    subscriptions.RequestSnapshot(guildId, RealtimeTopic.Playback);
                    return;
                }

                await PublishGuildEventAsync(
                    guildId,
                    eventName,
                    RealtimeCallbackNames.RepeatModeDelta,
                    repeat with
                    {
                        OriginOperationId = originOperationId
                    },
                    cancellationToken
                );
                return;
        }

        var snapshot = await snapshotProvider.GetPlaybackSnapshotAsync(guildId, cancellationToken);
        var fence = await bridge.PollAsync(guildId, null, cancellationToken);

        // A terminal command or a queue change advances the guild head without changing playback.
        if (snapshot.GuildId != guildId.ToString()
            || fence.GuildId != guildId
            || fence.Head < version
            || streamVersion is null
            || fence.PlaybackVersion != streamVersion)
        {
            subscriptions.RequestSnapshot(guildId, RealtimeTopic.Playback);
            return;
        }

        var updateSnapshot = new PlaybackSnapshotEvent(
            GuildId: snapshot.GuildId,
            EventName: eventName,
            UpdatedAtUtc: DateTimeOffset.UtcNow,
            Snapshot: snapshot,
            Version: version,
            StreamVersion: streamVersion,
            OriginOperationId: originOperationId
        );

        await PublishGuildEventAsync(
            guildId,
            eventName,
            RealtimeCallbackNames.PlaybackSnapshotChanged,
            updateSnapshot,
            cancellationToken
        );
    }

    /// <inheritdoc/>
    public async Task PublishQueueAsync(
        ulong guildId,
        string eventName,
        long version,
        long? streamVersion,
        string? originOperationId,
        CancellationToken cancellationToken = default
    )
    {
        var recipients = subscriptions.QueueRecipients(guildId);

        if (recipients.Count == 0)
        {
            return;
        }

        var snapshot = await snapshotProvider.GetQueueSnapshotAsync(guildId, cancellationToken);
        var fence = await bridge.PollAsync(guildId, null, cancellationToken);

        if (snapshot.GuildId != guildId.ToString() || fence.GuildId != guildId || fence.Head < version || streamVersion is null || fence.QueueVersion != streamVersion)
        {
            subscriptions.RequestSnapshot(guildId, RealtimeTopic.Queue);
            return;
        }

        var current = new QueueSnapshotEvent(
            GuildId: snapshot.GuildId,
            EventName: eventName,
            UpdatedAtUtc: DateTimeOffset.UtcNow,
            Snapshot: snapshot,
            Version: version,
            StreamVersion: streamVersion,
            OriginOperationId: originOperationId
        );

        var choices = new Dictionary<QueueSnapshotEvent, QueueDeltaEvent?>(ReferenceEqualityComparer.Instance);

        foreach (var group in recipients.GroupBy(pair => pair.Value.UserId))
        {
            var access = await identity.CheckGuildAccessAsync(group.Key, guildId, cancellationToken);

            if (access != GuildAccessStatus.Allowed)
            {
                continue;
            }

            foreach (var (connectionId, lease) in group)
            {
                if (!subscriptions.IsCurrent(guildId, connectionId, lease) || lease.Published?.StreamVersion >= streamVersion)
                {
                    continue;
                }

                var delta = SelectQueueDelta(previous: lease.Published, current: current, choices: choices);

                if (delta is null)
                {
                    await SendQueueSnapshotAsync(connectionId, current, cancellationToken);
                }
                else
                {
                    await SendQueueDeltaAsync(connectionId, delta, cancellationToken);
                }

                lease.Published = current;

                logger.LogDebug(
                    "Published queue operation {EventName} using {DeliveryType}. " +
                    "GuildId: {GuildId}, Version: {Version}, " +
                    "StreamVersion: {StreamVersion}",
                    eventName,
                    delta is null
                        ? RealtimeCallbackNames.QueueSnapshotChanged
                        : RealtimeCallbackNames.QueueDelta,
                    guildId,
                    version,
                    streamVersion
                );
            }
        }
    }

    private static QueueDeltaEvent? SelectQueueDelta(QueueSnapshotEvent? previous, QueueSnapshotEvent current, Dictionary<QueueSnapshotEvent, QueueDeltaEvent?> choices)
    {
        if (previous is null)
        {
            return null;
        }

        if (choices.TryGetValue(previous, out var existing))
        {
            return existing;
        }

        var delta = QueueDeltaBuilder.Select(previous, current);

        choices.Add(previous, delta);

        return delta;
    }

    private async Task SendQueueSnapshotAsync(string connectionId, QueueSnapshotEvent snapshot, CancellationToken cancellationToken)
    {
        await hubContext.Clients.Client(connectionId).SendAsync(RealtimeCallbackNames.QueueSnapshotChanged, snapshot, cancellationToken);

        RealtimeMetrics.Record(RealtimeTopic.Queue, RealtimeCallbackNames.QueueSnapshotChanged, snapshot, 1);
    }

    private async Task SendQueueDeltaAsync(string connectionId, QueueDeltaEvent delta, CancellationToken cancellationToken)
    {
        var client = hubContext.Clients.Client(connectionId);

        await client.SendAsync(RealtimeCallbackNames.QueueDelta, delta, cancellationToken);

        RealtimeMetrics.Record(RealtimeTopic.Queue, RealtimeCallbackNames.QueueDelta, delta, 1);

        var revision = new QueueRevisionEvent(
            GuildId: delta.GuildId,
            StreamVersion: delta.StreamVersion
        );

        await client.SendAsync(RealtimeCallbackNames.QueueRevision, revision, cancellationToken);

        RealtimeMetrics.Record(RealtimeTopic.Queue, RealtimeCallbackNames.QueueRevision, revision, 1);
    }

    /// <inheritdoc/>
    public async Task PublishGuildBotStatusAsync(
        ulong guildId,
        string eventName,
        long version,
        string? originOperationId,
        CancellationToken cancellationToken = default
    )
    {
        if (!subscriptions.HasSubscribers(guildId, RealtimeTopic.BotStatus))
        {
            return;
        }

        var snapshot = await snapshotProvider.GetGuildBotStatusSnapshotAsync(guildId, cancellationToken);
        var payload = new GuildBotStatusEvent(
            GuildId: guildId.ToString(),
            EventName: eventName,
            UpdatedAtUtc: DateTimeOffset.UtcNow,
            Snapshot: snapshot,
            Version: version,
            OriginOperationId: originOperationId
        );

        await PublishGuildEventAsync(guildId, eventName, RealtimeCallbackNames.GuildBotStatusChanged, payload, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task PublishAudioEffectsAsync(
        ulong guildId,
        string eventName,
        long version,
        string? originOperationId,
        CancellationToken cancellationToken = default
    )
    {
        var payload = new AudioEffectsRealtimeEvent(
            GuildId: guildId.ToString(),
            EventName: eventName,
            UpdatedAtUtc: DateTimeOffset.UtcNow,
            Version: version,
            OriginOperationId: originOperationId
        );

        await PublishGuildEventAsync(guildId, eventName, eventName, payload, cancellationToken);
    }

    /// <inheritdoc/>
    public Task PublishServerSettingsAsync(
        ulong guildId,
        string eventName,
        long version,
        string? originOperationId,
        CancellationToken cancellationToken
    )
    {
        var payload = new ServerSettingsRealtimeEvent(
            GuildId: guildId.ToString(),
            EventName: eventName,
            UpdatedAtUtc: DateTimeOffset.UtcNow,
            Version: version,
            OriginOperationId: originOperationId
        );

        return PublishGuildEventAsync(guildId, eventName, eventName, payload, cancellationToken);
    }

    private async Task PublishGuildEventAsync<TPayload>(ulong guildId, string eventName, string genericEventName, TPayload payload, CancellationToken cancellationToken)
    {
        var topic = payload switch
        {
            PlaybackSnapshotEvent or PlaybackStateDeltaEvent or RepeatModeDeltaEvent => RealtimeTopic.Playback,
            VolumeChangedEvent => RealtimeTopic.Volume,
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
                var ids = subscriptions.ReadyPlaybackConnections(guildId, userId);

                if (ids.Length > 0)
                {
                    await hubContext.Clients.Clients(ids)
                        .SendAsync(genericEventName, payload, cancellationToken);
                }
                continue;
            }

            var group = MobileUpdateGroups.UserGuild(guildId, userId, topic);
            await hubContext.Clients.Group(group).SendAsync(genericEventName, payload, cancellationToken);
        }

        logger.LogInformation("Published guild realtime event. GuildId: {GuildId}, EventName: {EventName}, GenericEventName: {GenericEventName}, SubscriberCount: {SubscriberCount}", guildId, eventName, genericEventName, subscribedUserIds.Count);
    }
}
