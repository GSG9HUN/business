namespace MelodiasMario.MobileGateway.Public.Realtime.Events;

/// <summary>
/// Describes a confirmed position or pause-state change for one playback attempt.
/// </summary>
public sealed record PlaybackStateDeltaEvent(
    string GuildId,
    string EventName,
    long Version,
    long StreamVersion,
    Guid PlaybackOperationId,
    bool IsPaused,
    int PositionSeconds,
    DateTimeOffset PositionUpdatedAtUtc
);
