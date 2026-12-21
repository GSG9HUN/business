namespace MelodiasMario.MobileGateway.Public.Realtime.Listening;

public sealed class PlaybackCursor(ulong guildId, long version)
{
    internal readonly Dictionary<string, (ulong UserId, HashSet<RealtimeTopic> Topics)> Connections = [];
    internal readonly Dictionary<string, HashSet<RealtimeTopic>> Pending = [];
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
