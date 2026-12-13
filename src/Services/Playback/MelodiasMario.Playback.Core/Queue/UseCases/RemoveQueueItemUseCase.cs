using MelodiasMario.Playback.Core.Queue.Models;

namespace MelodiasMario.Playback.Core.Queue.UseCases;

/// <summary>Resolves the one-based number inside the transaction and reads the title only after a successful removal.</summary>
public sealed class RemoveQueueItemUseCase(IQueueRepository queueRepository)
{
    public async Task<QueueRemoveResult> ExecuteAsync(
        ulong guildId,
        int trackNumber,
        Func<QueueItemRecord, string?> readTitle,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(readTitle);
        var result = await queueRepository.RemoveQueuedItemAtAsync(guildId, trackNumber, cancellationToken);
        if (!result.Success || result.RemovedItem is null)
        {
            return new QueueRemoveResult(false, trackNumber, result.QueueSize, null);
        }

        return new QueueRemoveResult(true, trackNumber, result.QueueSize, readTitle(result.RemovedItem));
    }
}
