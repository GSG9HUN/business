namespace MelodiasMario.MobileGateway.Public.Realtime.Events;

/// <summary>Absolute confirmed output. A null value means no confirmed volume exists yet.</summary>
public sealed record VolumeChangedEvent(
    string GuildId,
    string EventName,
    DateTimeOffset UpdatedAtUtc,
    int? VolumePercent,
    long Version,
    bool Reset = false);
