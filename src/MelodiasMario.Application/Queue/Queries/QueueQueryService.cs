using MelodiasMario.Application.Queue.Models;
using MelodiasMario.Application.Queue.Ports;

namespace MelodiasMario.Application.Queue.Queries;

/// <summary>Coordinates queue reads without changing transaction or playback-claim ownership.</summary>
/// <param name="queueReader">The read-only view of the existing repository instance.</param>
public sealed class QueueQueryService(IQueueReader queueReader)
{
    /// <summary>Reads waiting items before display history, preserving the existing read order.</summary>
    /// <param name="guildId">The authorized guild identifier.</param>
    /// <param name="cancellationToken">Cancels the existing repository reads.</param>
    /// <returns>The unmodified waiting and display projections.</returns>
    public async Task<QueueReadSnapshot> GetSnapshotAsync(ulong guildId, CancellationToken cancellationToken)
    {
        var queuedItems = await queueReader.GetQueuedItemsAsync(guildId, cancellationToken);
        var displayItems = await queueReader.GetDisplayItemsAsync(guildId, cancellationToken);

        return new QueueReadSnapshot(queuedItems, displayItems);
    }
}
