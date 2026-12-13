using MelodiasMario.Playback.Core.Queue.Models;

namespace MelodiasMario.Playback.Core.Queue.UseCases;

/// <summary>Shuffles decoded occurrences by durable identity so duplicate tracks keep their requester and source.</summary>
public sealed class ShuffleQueueUseCase<TTrack>(
    GetQueueUseCase<TTrack> getQueueUseCase,
    IQueueRepository queueRepository) where TTrack : class
{
    public async Task<QueueShuffleResult> ExecuteAsync(ulong guildId, CancellationToken cancellationToken)
    {
        var queue = await getQueueUseCase.ExecuteAsync(guildId, false, cancellationToken);
        var expected = queue.WaitingIds;
        if (expected.Count < 2)
        {
            return new QueueShuffleResult(false, expected.Count);
        }

        var shuffled = expected.ToArray();
        cancellationToken.ThrowIfCancellationRequested();
        Random.Shared.Shuffle(shuffled);
        if (shuffled.SequenceEqual(expected))
        {
            (shuffled[0], shuffled[1]) = (shuffled[1], shuffled[0]);
        }

        var saved = await queueRepository.TryShuffleAsync(guildId, expected, shuffled, cancellationToken);
        return new QueueShuffleResult(saved, expected.Count, QueueChanged: !saved);
    }
}
