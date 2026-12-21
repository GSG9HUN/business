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

            stream.Connections[connectionId] = (userId, (topics ?? Enum.GetValues<RealtimeTopic>()).ToHashSet());
            Interlocked.Increment(ref stream.Generation);
        }

        Wake();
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
}
