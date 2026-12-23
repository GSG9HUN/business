namespace MelodiasMario.MobileGateway.Public.Realtime.Events;

public sealed record ServerSettingsRealtimeEvent(
    string GuildId,
    string EventName,
    DateTimeOffset UpdatedAtUtc,
    long Version = 0,
    bool Reset = false);
