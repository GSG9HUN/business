namespace MelodiasMario.Playback.Core.Realtime.Payloads;

public sealed record QueueItemMovedPayload(
    long QueueItemId,
    int TargetPosition
);
