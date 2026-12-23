using System.Threading.Channels;

namespace MelodiasMario.MobileGateway.Public.Realtime.Listening;

/// <summary>Track only groups with local connections. One background reader owns each cursor.</summary>
public sealed class PlaybackSubscriptions
{
    private readonly Dictionary<ulong, PlaybackCursor> _streams = [];
    private readonly Channel<bool> _wake = Channel.CreateBounded<bool>(1);

    /// <summary>
    /// Adds a connection to the playback subscriptions for a specific guild, initializing the playback cursor if it does not already exist. The connection will receive updates for the specified topics.
    /// </summary>
    /// <param name="guildId">The ID of the guild to which to add the connection.</param>
    /// <param name="connectionId">The ID of the connection to add.</param>
    /// <param name="head">The initial position of the playback cursor.</param>
    /// <param name="userId">The ID of the user associated with the connection.</param>
    /// <param name="topics">The topics for which the connection will receive updates.</param>
    public void Join(ulong guildId, string connectionId, long head, ulong userId = 0, IEnumerable<RealtimeTopic>? topics = null)
    {
        lock (_streams)
        {
            if (!_streams.TryGetValue(guildId, out var stream))
            {
                stream = new PlaybackCursor(guildId, head);
                _streams.Add(guildId, stream);
            }

            SetTopics(stream, connectionId, userId, (topics ?? Enum.GetValues<RealtimeTopic>()).ToHashSet());
        }

        Wake();
    }

    /// <summary>Updates a joined socket without rewinding the durable cursor.</summary>
    public void UpdateTopics(ulong guildId, string connectionId, IEnumerable<RealtimeTopic> topics)
    {
        lock (_streams)
        {
            if (!_streams.TryGetValue(guildId, out var stream) || !stream.Connections.TryGetValue(connectionId, out var previous))
            {
                throw new InvalidOperationException("The connection has not joined this guild.");
            }

            SetTopics(stream, connectionId, previous.UserId, topics.ToHashSet());
        }

        Wake();
    }

    private static void SetTopics(PlaybackCursor stream, string id, ulong userId, HashSet<RealtimeTopic> topics)
    {
        var previous = stream.Connections.TryGetValue(id, out var current) && current.UserId == userId ? current.Topics : new HashSet<RealtimeTopic>();
        stream.Connections[id] = (userId, topics);

        if (!topics.Contains(RealtimeTopic.Queue))
        {
            stream.Queues.Remove(id);
        }
        else if (!previous.Contains(RealtimeTopic.Queue))
        {
            stream.Queues[id] = new QueueDelivery(userId);
        }

        if (topics.Contains(RealtimeTopic.Playlists) && !previous.Contains(RealtimeTopic.Playlists))
        {
            Interlocked.Increment(ref stream.PlaylistDemand);
        }

        var added = topics.Except(previous)
            .Where(topic => topic is RealtimeTopic.Playback or RealtimeTopic.Queue or RealtimeTopic.BotStatus
                or RealtimeTopic.AudioEffects or RealtimeTopic.Settings or RealtimeTopic.Volume)
            .ToHashSet();

        if (stream.Pending.Remove(id, out var pending))
        {
            added.UnionWith(pending.Intersect(topics));
        }

        if (added.Count > 0)
        {
            stream.Pending[id] = added;
            Interlocked.Increment(ref stream.Generation);
        }
    }

    /// <summary>
    /// Begins capturing the current playback and queue state for a guild, returning a delegate that can be invoked to publish the captured state to authorized subscribers. The delegate should be called after the capture is complete to ensure that any pending updates are processed.
    /// </summary>
    /// <param name="guildId">The ID of the guild for which to capture playback and queue state.</param>
    /// <param name="recoverAll">A value indicating whether to recover all topics or only pending ones.</param>
    /// <returns>A tuple containing the captured audience and a delegate to complete the capture.</returns>
    internal (Dictionary<RealtimeTopic, List<(string Id, ulong UserId)>> Audience, Action Complete) BeginCapture(ulong guildId, bool recoverAll)
    {
        lock (_streams)
        {
            var audience = new Dictionary<RealtimeTopic, List<(string, ulong)>>();

            if (!_streams.TryGetValue(guildId, out var stream))
            {
                return (audience, () => { }
                );
            }

            var requests = stream.Pending.ToArray();

            foreach (var (id, connection) in stream.Connections)
            {
                var topics = recoverAll ? connection.Topics : stream.Pending.GetValueOrDefault(id);

                if (topics is null)
                {
                    continue;
                }

                foreach (var topic in topics)
                {
                    if (topic == RealtimeTopic.Volume && topics.Contains(RealtimeTopic.Playback))
                    {
                        // This connection is already receiving the volume in its full playback baseline.
                        continue;
                    }

                    if (!audience.TryGetValue(topic, out var consumers))
                    {
                        consumers = [];
                        audience.Add(topic, consumers);
                    }

                    consumers.Add((id, connection.UserId));
                }
            }

            return (audience, () =>
            {
                lock (_streams)
                {
                    foreach (var (id, request) in requests)
                    {
                        if (stream.Pending.GetValueOrDefault(id) == request)
                        {
                            stream.Pending.Remove(id);
                        }
                    }
                }
            }
            );
        }
    }

    internal string[] ReadyPlaybackConnections(ulong guildId, ulong userId)
    {
        lock (_streams)
        {
            if (!_streams.TryGetValue(guildId, out var stream))
            {
                return [];
            }

            return stream.Connections
                .Where(pair => pair.Value.UserId == userId
                    && pair.Value.Topics.Contains(RealtimeTopic.Playback)
                    && stream.Pending.GetValueOrDefault(pair.Key)?.Contains(RealtimeTopic.Playback) != true)
                .Select(pair => pair.Key)
                .ToArray();
        }
    }

    internal Dictionary<string, QueueDelivery> QueueRecipients(ulong guildId)
    {
        lock (_streams)
        {
            return _streams.TryGetValue(guildId, out var stream) ? new(stream.Queues) : [];
        }
    }

    internal bool IsCurrent(ulong guildId, string id, QueueDelivery delivery)
    {
        lock (_streams)
        {
            return _streams.TryGetValue(guildId, out var stream)
                && stream.Queues.GetValueOrDefault(id) == delivery;
        }
    }

    internal void RequestSnapshot(ulong guildId, RealtimeTopic topic, string? connectionId = null)
    {
        lock (_streams)
        {
            if (!_streams.TryGetValue(guildId, out var stream))
            {
                return;
            }

            foreach (var (id, connection) in stream.Connections)
            {
                if ((connectionId is not null && id != connectionId) || !connection.Topics.Contains(topic))
                {
                    continue;
                }

                if (topic == RealtimeTopic.Queue)
                {
                    stream.Queues[id] = new QueueDelivery(connection.UserId);
                }

                var pending = stream.Pending.GetValueOrDefault(id);
                stream.Pending[id] = new HashSet<RealtimeTopic>(pending ?? []) { topic };
            }

            Interlocked.Increment(ref stream.Generation);
        }

        Wake();
    }

    internal bool IsSubscribed(ulong guildId, string id, ulong userId, RealtimeTopic topic)
    {
        lock (_streams)
        {
            return _streams.TryGetValue(guildId, out var stream)
                && stream.Connections.TryGetValue(id, out var current)
                && current.UserId == userId && current.Topics.Contains(topic);
        }
    }

    /// <summary>
    /// Removes a connection from the playback subscriptions for a specific guild, cleaning up any associated state and removing the playback cursor if there are no remaining connections for the guild.
    /// </summary>
    public void Leave(string connectionId, ulong? guildId = null)
    {
        lock (_streams)
        {
            foreach (var stream in _streams.Values.ToArray())
            {
                if (guildId.HasValue && guildId != stream.GuildId)
                {
                    continue;
                }

                stream.Pending.Remove(connectionId);
                stream.Queues.Remove(connectionId);
                if (stream.Connections.Remove(connectionId) && stream.Connections.Count == 0)
                {
                    _streams.Remove(stream.GuildId);
                }
            }
        }
    }

    /// <summary>
    /// Determines whether there are any active subscribers for a specific guild and topic, optionally filtering by user ID.
    /// </summary>
    /// <param name="guildId">The ID of the guild to check.</param>
    /// <param name="topic">The topic to check.</param>
    /// <returns>true if there are active subscribers; otherwise, false.</returns>
    public bool HasSubscribers(ulong guildId, RealtimeTopic topic)
    {
        lock (_streams)
        {
            return _streams.TryGetValue(guildId, out var stream)
                && stream.Connections.Values.Any(connection => connection.Topics.Contains(topic));
        }
    }

    internal int ConnectionCount(ulong guildId, RealtimeTopic topic, ulong? userId = null)
    {
        lock (_streams)
        {
            return _streams.TryGetValue(guildId, out var stream)
                ? stream.Connections.Values.Count(connection => connection.Topics.Contains(topic)
                    && (userId is null || connection.UserId == userId))
                : 0;
        }
    }

    internal IReadOnlyList<ulong> Subscribers(ulong guildId, RealtimeTopic topic)
    {
        lock (_streams)
        {
            return _streams.TryGetValue(guildId, out var stream)
                ? stream.Connections.Values.Where(connection => connection.Topics.Contains(topic))
                    .Select(connection => connection.UserId).Distinct().ToArray() : [];
        }
    }

    internal PlaybackCursor[] Active()
    {
        lock (_streams)
        {
            return _streams.Values.ToArray();
        }
    }

    internal void Wake() => _wake.Writer.TryWrite(true);

    internal async Task WaitAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(3));
        try
        {
            await _wake.Reader.ReadAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Poll the durable stream even without a local wake-up.
        }
    }
}
