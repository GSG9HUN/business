using MelodiasMario.Playback.Contracts.QueueSnapshot.V1;

namespace MelodiasMario.MobileGateway.Public.Realtime.Events;

/// <summary>
/// Carries an authoritative queue snapshot and its stream revision.
/// </summary>
public sealed record QueueSnapshotEvent(
    string GuildId,
    string EventName,
    DateTimeOffset UpdatedAtUtc,
    QueueResponse Snapshot,
    long Version = 0,
    bool Reset = false,
    long? StreamVersion = null
);
