using MelodiasMario.MobileGateway.Public.Realtime.Events;
using MelodiasMario.Playback.Contracts.QueueSnapshot.V1;
using MelodiasMario.Playback.Contracts.Realtime;

namespace MelodiasMario.MobileGateway.Realtime.Publishing;

/// <summary>
/// Builds queue changes using durable occurrence identifiers.
/// </summary>
internal static class QueueDeltaBuilder
{
    /// <summary>Compares equivalent wire payloads, including the origin of the current revision.</summary>
    internal static QueueDeltaEvent? Select(QueueSnapshotEvent previous, QueueSnapshotEvent current)
    {
        if (current.Reset || previous.StreamVersion is not { } last || current.StreamVersion is not { } next
            || next <= 0 || last != next - 1 || previous.Version >= current.Version
            || current.EventName is not (PlaybackDeltaSources.QueueItemsAdded
                or PlaybackDeltaSources.QueueItemRemoved or PlaybackDeltaSources.QueueItemMoved))
        {
            return null;
        }

        var delta = Create(previous.Snapshot, current.Snapshot, current.EventName, current.Version, next, current.UpdatedAtUtc);

        if (delta is null)
        {
            return null;
        }

        delta = delta with
        {
            OriginOperationId = current.OriginOperationId
        };

        return RealtimeMetrics.IsSmaller(current, delta) ? delta : null;
    }

    private static QueueDeltaEvent? Create(QueueResponse previous, QueueResponse current, string eventName, long version, long streamVersion, DateTimeOffset updatedAtUtc)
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
            UpdatedAtUtc: updatedAtUtc,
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

            // The order vector supplies positions. URI-less tracks also use position as a fallback display ID.
            if (!previousById.TryGetValue(id, out var oldTrack) || (oldTrack != track && (string.IsNullOrWhiteSpace(track.TrackUri) || oldTrack with
            {
                Position = track.Position
            } != track)))
            {
                upserts.Add(track);
            }
        }

        return new QueueListDelta(Order: order, Upserts: upserts);
    }
}
