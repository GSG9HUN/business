using System.Collections.Concurrent;

namespace MelodiasMario.Playback.Core.Lifecycle.Internal;

/// <summary>Only a continuous five-minute absence in the same generation can admit an automatic leave.</summary>
public sealed class EmptyChannelCountdown(TimeProvider clock)
{
    private readonly ConcurrentDictionary<ulong, (long Generation, long Since)> _empty = new();

    public void Cancel(ulong guildId) => _empty.TryRemove(guildId, out _);

    public bool IsDue(ulong guildId, long generation)
    {
        var entry = _empty.AddOrUpdate(guildId, _ => (generation, clock.GetTimestamp()),
            (_, old) => old.Generation == generation ? old : (generation, clock.GetTimestamp()));
        return clock.GetElapsedTime(entry.Since) >= TimeSpan.FromMinutes(5);
    }

    public bool StillDue(ulong guildId, long generation) =>
        _empty.TryGetValue(guildId, out var entry) && entry.Generation == generation
        && clock.GetElapsedTime(entry.Since) >= TimeSpan.FromMinutes(5);
}
