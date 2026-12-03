using MelodiasMario.Interface.Service.Persistence.Models.Queue;

namespace MelodiasMario.Application.Queue.Ports;

/// <summary>Exposes queue reads without granting mutation or playback-claim capabilities.</summary>
public interface IQueueReader
{
    /// <summary>Reads waiting occurrences in the repository's existing order.</summary>
    Task<IReadOnlyList<QueueItemRecord>> GetQueuedItemsAsync(ulong guildId, CancellationToken cancellationToken = default);

    /// <summary>Reads active and completed batch occurrences for display.</summary>
    Task<IReadOnlyList<QueueItemRecord>> GetDisplayItemsAsync(ulong guildId, CancellationToken cancellationToken = default);

    /// <summary>Reads the specified guild-owned occurrence identities.</summary>
    Task<IReadOnlyList<QueueItemRecord>> GetSnapshotItemsAsync(
        ulong guildId,
        IReadOnlyCollection<long> queueItemIds,
        CancellationToken cancellationToken
    );
}
