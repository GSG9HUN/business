namespace MelodiasMario.Playback.Core.Realtime.Payloads;

public sealed record PlaybackStateChangedPayload(
    Guid PlaybackOperationId,
    bool IsPaused,
    int PositionSeconds,
    DateTimeOffset PositionUpdatedAtUtc
);
