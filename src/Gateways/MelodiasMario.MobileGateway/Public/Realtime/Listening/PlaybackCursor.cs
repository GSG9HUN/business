namespace MelodiasMario.MobileGateway.Public.Realtime.Listening;

/// <summary>
/// Represents a cursor for tracking the playback event stream position and associated state for a specific guild.
/// </summary>
/// <param name="guildId">The ID of the guild for which to track playback events.</param>
/// <param name="version">The version of the playback cursor.</param>
public sealed class PlaybackCursor(ulong guildId, long version)
{
    internal readonly Dictionary<string, (ulong UserId, HashSet<RealtimeTopic> Topics)> Connections = [];
    internal readonly Dictionary<string, HashSet<RealtimeTopic>> Pending = [];
    internal readonly Dictionary<string, QueueDelivery> Queues = [];

    internal int PlaylistDemand;
    internal int Generation;
    internal int PublishedGeneration = -1;
    internal long? PlaylistVersion;
    internal int PlaylistGeneration = -1;

    private readonly HashSet<Guid> _seen = [];
    private readonly Queue<Guid> _recent = [];

    public ulong GuildId { get; } = guildId;
    public long Version { get; private set; } = version;

    internal bool Seen(Guid id) => _seen.Contains(id);

    internal void Advance(long next, Guid? id = null)
    {
        Version = next;
        if (id.HasValue && _seen.Add(id.Value))
        {
            _recent.Enqueue(id.Value);
            if (_recent.Count > 1024)
            {
                _seen.Remove(_recent.Dequeue());
            }
        }
    }
}
