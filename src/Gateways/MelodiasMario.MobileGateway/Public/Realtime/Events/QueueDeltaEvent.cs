namespace MelodiasMario.MobileGateway.Public.Realtime.Events;

/// <summary>
/// Describes an incremental update to the waiting queue and display history.
/// </summary>
public sealed record QueueDeltaEvent(
    string GuildId,
    string EventName,
    DateTimeOffset UpdatedAtUtc,
    long Version,
    long StreamVersion,
    QueueListDelta Tracks,
    QueueListDelta DisplayTracks
);
