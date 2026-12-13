using MelodiasMario.Playback.Core.Queue.Models;

namespace MelodiasMario.Playback.Core.Queue.UseCases;

/// <summary>Validates a whole enqueue request before handing it to the transactional capacity check.</summary>
public sealed class AddToQueueUseCase(IQueueRepository queueRepository)
{
    public Task ExecuteAsync(ulong guildId, IReadOnlyList<QueueItemToEnqueue> items, bool playNext, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0)
        {
            return Task.CompletedTask;
        }

        foreach (var item in items)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(item.TrackIdentifier);
        }

        return playNext
            ? queueRepository.EnqueueNextAsync(guildId, items, cancellationToken)
            : queueRepository.EnqueueManyAsync(guildId, items, cancellationToken);
    }
}
