using MelodiasMario.Playback.Core.Queue.Models;

namespace MelodiasMario.Playback.Core.Queue.UseCases;

/// <summary>Returns the newest canonical batches, including any active one, for bounded Discord pagination.</summary>
public sealed class GetQueueHistoryUseCase(IQueueRepository queueRepository)
{
    public Task<IReadOnlyList<PlaybackBatchRecord>> ExecuteAsync(ulong guildId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return queueRepository.GetRecentBatchesAsync(guildId, 25, cancellationToken);
    }
}
