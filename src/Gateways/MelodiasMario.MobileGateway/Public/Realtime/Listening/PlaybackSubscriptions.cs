using System.Threading.Channels;

namespace MelodiasMario.MobileGateway.Public.Realtime.Listening;

/// <summary>Track only groups with local connections. One background reader owns each cursor.</summary>
public sealed class PlaybackSubscriptions
{
    private readonly Dictionary<ulong, PlaybackCursor> _streams = [];
    private readonly Channel<bool> _wake = Channel.CreateBounded<bool>(1);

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
            if (!_streams.TryGetValue(guildId, out var stream)
                || !stream.Connections.TryGetValue(connectionId, out var previous))
            {
                throw new InvalidOperationException("The connection has not joined this guild.");
            }

            SetTopics(stream, connectionId, previous.UserId, topics.ToHashSet());
        }

        Wake();
    }

    private static void SetTopics(PlaybackCursor stream, string id, ulong userId, HashSet<RealtimeTopic> topics)
    {
        var previous = stream.Connections.TryGetValue(id, out var current) ? current.Topics : new HashSet<RealtimeTopic>();
        stream.Connections[id] = (userId, topics);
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

    // Snapshot the audience before reading. Only acknowledge the exact requests that survived the outbox fence.
    internal (Dictionary<RealtimeTopic, List<(string Id, ulong UserId)>> Audience, Action Complete)
        BeginCapture(ulong guildId, bool recoverAll)
    {
        lock (_streams)
        {
            var audience = new Dictionary<RealtimeTopic, List<(string, ulong)>>();
            if (!_streams.TryGetValue(guildId, out var stream))
            {
                return (audience, () => { });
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
            });
        }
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
                if (stream.Connections.Remove(connectionId) && stream.Connections.Count == 0)
                {
                    _streams.Remove(stream.GuildId);
                }
            }
        }
    }

    /// <summary>Checks topic demand before reading a snapshot from its owner.</summary>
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

    /// <summary>
    /// Returns subscribed connections that already have a playback baseline.
    /// </summary>
    internal string[] ReadyPlaybackConnections(ulong guildId, ulong userId)
    {
        lock (_streams)
        {
            if (!_streams.TryGetValue(guildId, out var stream))
            {
                return [];
            }

            return stream.Connections
                .Where(connection =>
                    connection.Value.UserId == userId
                    && connection.Value.Topics.Contains(RealtimeTopic.Playback)
                    && stream.Pending
                        .GetValueOrDefault(connection.Key)?
                        .Contains(RealtimeTopic.Playback) != true)
                .Select(connection => connection.Key)
                .ToArray();
        }
    }

    /// <summary>
    /// Schedules an authoritative snapshot for an affected topic.
    /// </summary>
    internal void RequestSnapshot(ulong guildId, RealtimeTopic topic)
    {
        lock (_streams)
        {
            if (!_streams.TryGetValue(guildId, out var stream))
            {
                return;
            }

            foreach (var (connectionId, connection) in stream.Connections)
            {
                if (!connection.Topics.Contains(topic))
                {
                    continue;
                }

                var pending = stream.Pending.GetValueOrDefault(connectionId);

                stream.Pending[connectionId] = new HashSet<RealtimeTopic>(pending ?? [])
                {
                    topic
                };
            }

            Interlocked.Increment(ref stream.Generation);
        }

        Wake();
    }
}
