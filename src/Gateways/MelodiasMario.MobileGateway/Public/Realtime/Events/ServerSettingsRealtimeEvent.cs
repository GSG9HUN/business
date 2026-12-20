namespace MelodiasMario.MobileGateway.Public.Realtime.Events;

public sealed record ServerSettingsRealtimeEvent(
    string GuildId,
    string EventName,
    DateTimeOffset UpdatedAtUtc
);
