namespace MelodiasMario.Playback.Core.Realtime.Payloads;

public sealed record QueueItemRemovedPayload(
    long QueueItemId,
    DateTimeOffset SkippedAtUtc
);
