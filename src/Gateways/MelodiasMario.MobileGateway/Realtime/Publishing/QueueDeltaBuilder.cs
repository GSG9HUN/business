using MelodiasMario.MobileGateway.Public.Realtime.Events;
using MelodiasMario.Playback.Contracts.QueueSnapshot.V1;

namespace MelodiasMario.MobileGateway.Realtime.Publishing;

/// <summary>
/// Builds queue changes using durable occurrence identifiers.
/// </summary>
internal static class QueueDeltaBuilder
{
    internal static QueueDeltaEvent? Create(QueueResponse previous, QueueResponse current, string eventName, long version, long streamVersion)
    {
        if (previous.GuildId != current.GuildId || current.TrackCount != current.Tracks.Count)
        {
            return null;
        }

        var tracks = CreateListDelta(previous.Tracks, current.Tracks);

        var displayTracks = CreateListDelta(previous.DisplayTracks, current.DisplayTracks);

        if (tracks is null || displayTracks is null)
        {
            return null;
        }

        return new QueueDeltaEvent(
            GuildId: current.GuildId,
            EventName: eventName,
            UpdatedAtUtc: DateTimeOffset.UtcNow,
            Version: version,
            StreamVersion: streamVersion,
            Tracks: tracks,
            DisplayTracks: displayTracks
        );
    }

    private static QueueListDelta? CreateListDelta(IReadOnlyList<QueueTrackResponse> previous, IReadOnlyList<QueueTrackResponse> current)
    {
        var previousById = new Dictionary<string, QueueTrackResponse>(StringComparer.Ordinal);

        foreach (var track in previous)
        {
            if (string.IsNullOrWhiteSpace(track.QueueItemId) || !previousById.TryAdd(track.QueueItemId, track))
            {
                return null;
            }
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var order = new List<string>(current.Count);
        var upserts = new List<QueueTrackResponse>();

        foreach (var track in current)
        {
            var id = track.QueueItemId;

            if (string.IsNullOrWhiteSpace(id) || !seen.Add(id))
            {
                return null;
            }

            order.Add(id);

            if (!previousById.TryGetValue(id, out var oldTrack) || oldTrack != track)
            {
                upserts.Add(track);
            }
        }

        return new QueueListDelta(Order: order, Upserts: upserts);
    }
}
