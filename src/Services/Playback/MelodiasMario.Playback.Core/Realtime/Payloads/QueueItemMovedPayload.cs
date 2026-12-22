namespace MelodiasMario.Playback.Core.Realtime.Payloads;

/// <summary>
/// Identifies a moved queue occurrence and its one-based target position.
/// </summary>
public sealed record QueueItemMovedPayload(
    long QueueItemId,
    int TargetPosition
);
