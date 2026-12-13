using MelodiasMario.Playback.Core.Queue.Models;

namespace MelodiasMario.Playback.Core.Queue.UseCases;

/// <summary>Moves zero-based waiting positions only while the observed order still matches.</summary>
public sealed class MoveQueueItemUseCase(IQueueRepository queueRepository)
{
    public async Task<QueueMoveResult> ExecuteAsync(ulong guildId, int fromIndex, int toIndex, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var rows = await queueRepository.GetQueuedItemsAsync(guildId, cancellationToken);
        var ids = rows.Where(row => row.GuildId == guildId && row.State == QueueItemState.Queued)
            .Select(row => row.Id)
            .ToArray();
        cancellationToken.ThrowIfCancellationRequested();
        var moved = fromIndex >= 0 && fromIndex < ids.Length && toIndex >= 0 && toIndex < ids.Length
            && await queueRepository.MoveQueuedItemAsync(guildId, ids, fromIndex, toIndex, cancellationToken);
        return new QueueMoveResult(moved, fromIndex, toIndex, ids.Length);
    }
}
