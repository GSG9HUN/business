using MelodiasMario.Playback.Contracts.QueueSnapshot.V1;

namespace MelodiasMario.MobileGateway.Mapping;

public sealed class QueueResponseMapper(TrackResponseMapper mapper)
{
    public QueueResponse MapWithHistory(
        ulong guildId,
        IReadOnlyList<QueueItemRecord> queueItems,
        IReadOnlyList<QueueItemRecord> displayItems)
    {
        var displayTracks = new List<QueueTrackResponse>();

        var orderedItems = displayItems.OrderBy(item => item.SkippedAtUtc ?? item.PlayedAtUtc ?? DateTimeOffset.MaxValue)
            .ThenBy(item => item.Id);

        foreach (var item in orderedItems)
        {
            var track = mapper.TryMapQueueTrack(item.TrackIdentifier, item.Position, item.RequestedBy);

            if (track is not null)
            {
                displayTracks.Add(WithOccurrence(track, item));
            }
        }

        return Map(guildId, queueItems) with
        {
            DisplayTracks = displayTracks
        };
    }

    private static QueueTrackResponse WithOccurrence(QueueTrackResponse track, QueueItemRecord item)
    {
        return track with
        {
            QueueItemId = item.Id.ToString(),
            BatchId = item.EnqueueGroupId.ToString(),
            BatchPosition = item.BatchPosition,
            State = item.State == QueueItemState.Starting ? "Queued" : item.State.ToString(),
            CompletedAtUtc = item.SkippedAtUtc ?? item.PlayedAtUtc
        };
    }

    public QueueResponse Map(ulong guildId, IReadOnlyList<QueueItemRecord> queueItems)
    {
        var tracks = new List<QueueTrackResponse>(queueItems.Count);
        var position = 1;

        foreach (var item in queueItems)
        {
            var mappedTrack = mapper.TryMapQueueTrack(item.TrackIdentifier, position, item.RequestedBy);

            if (mappedTrack is null)
            {
                continue;
            }

            tracks.Add(WithOccurrence(mappedTrack, item));
            position++;
        }

        return new QueueResponse(guildId.ToString(), tracks.Count, tracks);
    }
}
