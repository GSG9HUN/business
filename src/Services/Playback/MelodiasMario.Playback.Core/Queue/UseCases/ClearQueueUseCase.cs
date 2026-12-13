namespace MelodiasMario.Playback.Core.Queue.UseCases;

/// <summary>Skips waiting occurrences and returns the committed number of changes.</summary>
public sealed class ClearQueueUseCase(IQueueRepository queueRepository)
{
    public Task<int> ExecuteAsync(ulong guildId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return queueRepository.MarkAllQueuedAsSkippedWithCountAsync(guildId, cancellationToken);
    }
}
