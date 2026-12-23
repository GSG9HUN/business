using MelodiasMario.Playback.Contracts.QueueSnapshot.V1;

namespace MelodiasMario.MobileGateway.Public.Realtime.Events;

/// <summary>
/// Describes the next occurrence order and newly added or changed tracks.
/// </summary>
public sealed record QueueListDelta(
    IReadOnlyList<string> Order,
    IReadOnlyList<QueueTrackResponse> Upserts
);
