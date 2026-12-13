using MelodiasMario.Playback.Core.Queue.Models;

namespace MelodiasMario.Playback.Core.Queue.UseCases;

/// <summary>Restores the waiting queue and optionally the current heading. This operation can repair corrupt entries.</summary>
public sealed class GetQueueUseCase<TTrack>(
    IQueueRepository queueRepository,
    IQueueTrackReader<TTrack> tracks) where TTrack : class
{
    public async Task<QueueView<TTrack>> ExecuteAsync(ulong guildId, bool includeCurrent, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var items = await queueRepository.GetQueuedItemsAsync(guildId, cancellationToken);
        var waiting = new List<TTrack>(items.Count);
        var ids = new List<long>(items.Count);
        foreach (var item in items)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (item.GuildId != guildId || item.State is not (QueueItemState.Queued or QueueItemState.Starting))
            {
                continue;
            }

            var track = tracks.Decode(item);
            if (track is not null)
            {
                waiting.Add(track);
                ids.Add(item.Id);
            }
            else if (item.State == QueueItemState.Queued)
            {
                // A concurrent claim wins. Never retry a failed repair against a different occurrence.
                cancellationToken.ThrowIfCancellationRequested();
                await queueRepository.TryMarkQueuedAsSkippedAsync(guildId, item.Id, cancellationToken);
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        var current = includeCurrent ? await tracks.GetCurrentAsync(guildId, cancellationToken) : null;
        return new QueueView<TTrack>(waiting, current, ids);
    }
}
