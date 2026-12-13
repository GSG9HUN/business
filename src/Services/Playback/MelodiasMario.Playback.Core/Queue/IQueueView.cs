using MelodiasMario.Playback.Core.Queue.Models;

namespace MelodiasMario.Playback.Core.Queue;

public interface IQueueView
{
    /// <summary>Reads captured occurrences within one authorized guild, independent of their current playback state.</summary>
    Task<IReadOnlyList<QueueItemRecord>> GetSnapshotItemsAsync(
        ulong guildId,
        IReadOnlyCollection<long> queueItemIds,
        CancellationToken cancellationToken);

    /// <summary>Returns complete active enqueue batches, or the most recent batch when playback has ended.</summary>
    Task<IReadOnlyList<QueueItemRecord>> GetDisplayItemsAsync(ulong guildId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads waiting and pending-start queue entries in durable queue position order.
    /// </summary>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>The matching records in the documented order, or an empty collection when none match.</returns>
    Task<IReadOnlyList<QueueItemRecord>> GetQueuedItemsAsync(ulong guildId, CancellationToken cancellationToken = default);
}
