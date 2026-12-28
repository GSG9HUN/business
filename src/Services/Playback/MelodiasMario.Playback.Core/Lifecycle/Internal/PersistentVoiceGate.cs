using System.Collections.Concurrent;

namespace MelodiasMario.Playback.Core.Lifecycle.Internal;

/// <summary>
/// Serializes persistent voice recovery, preference changes, and explicit leave operations per guild.
/// </summary>
public sealed class PersistentVoiceGate
{
    private readonly ConcurrentDictionary<ulong, SemaphoreSlim> _gates = new();

    /// <summary>
    /// Returns the shared semaphore for the specified guild.
    /// </summary>
    /// <param name="guildId">The guild whose persistent voice operations must not overlap.</param>
    /// <returns>The shared semaphore; each successful acquisition must have exactly one release.</returns>
    private readonly ConcurrentDictionary<ulong, long> _versions = new();

    public long Revision(ulong guildId) => _versions.GetValueOrDefault(guildId);

    public void Invalidate(ulong guildId) => _versions.AddOrUpdate(guildId, 1, static (_, previous) => previous + 1);

    public SemaphoreSlim Get(ulong guildId)
    {
        return _gates.GetOrAdd(guildId, static _ => new SemaphoreSlim(1, 1));
    }
}
