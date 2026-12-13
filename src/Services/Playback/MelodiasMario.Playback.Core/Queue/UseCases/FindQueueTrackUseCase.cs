using MelodiasMario.Playback.Core.Queue.Models;

namespace MelodiasMario.Playback.Core.Queue.UseCases;

/// <summary>Finds waiting tracks without repair. A null query requests the post-move preview.</summary>
public sealed class FindQueueTrackUseCase<TTrack>(
    IQueueRepository queueRepository,
    IQueueTrackReader<TTrack> tracks) where TTrack : class
{
    /// <summary>Returns null for invalid input and an empty collection for a valid search with no matches.</summary>
    public async Task<IReadOnlyList<KeyValuePair<int, string>>?> ExecuteAsync(
        ulong guildId, string? query, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (query is not null && (string.IsNullOrWhiteSpace(query) || query.Length > 200))
        {
            return null;
        }

        var search = query?.Trim() ?? string.Empty;
        var items = await queueRepository.GetQueuedItemsAsync(guildId, cancellationToken);
        var results = new List<KeyValuePair<int, string>>();
        for (var index = 0; index < items.Count && results.Count < 10; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var item = items[index];
            if (item.GuildId != guildId || item.State != QueueItemState.Queued)
            {
                continue;
            }

            var label = tracks.ReadLabel(item);
            if (label is null || !label.Contains(search, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var bounded = label.Length > 150 ? label[..147] + "..." : label;
            results.Add(new(index + 1, bounded.Replace('\n', ' ').Replace('\r', ' ')));
        }

        return results;
    }
}
