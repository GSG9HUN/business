using MelodiasMario.Playback.Core.Queue;

namespace MelodiasMario.Playback.Core.PlaylistIntegration;

/// <summary>Resolves selected occurrences in bounded batches for the queue capture workflow.</summary>
public sealed class QueueSnapshotReader(IQueueView queueView, ITrackMetadataDecoder decoder) : IQueueSnapshotReader
{
    private const int BatchSize = 1000;

    /// <summary>Retains the actual guild and occurrence IDs so capture can reject mismatches.</summary>
    public async Task<IReadOnlyList<QueueOccurrence>> ReadAsync(
        ulong guildId,
        IReadOnlyCollection<long> ids,
        CancellationToken cancellationToken
    )
    {
        var occurrences = new List<QueueOccurrence>(ids.Count);

        foreach (var batch in ids.Chunk(BatchSize))
        {
            var items = await queueView.GetSnapshotItemsAsync(guildId, batch, cancellationToken);

            foreach (var item in items)
            {
                var track = decoder.Decode(item.TrackIdentifier);
                var duration = (int)Math.Clamp(track?.Duration.TotalSeconds ?? 0, 0, int.MaxValue);
                occurrences.Add(new QueueOccurrence(item.GuildId, item.Id, item.TrackIdentifier, track?.Uri, duration, track?.ArtworkUri));
            }
        }

        return occurrences;
    }
}
