namespace MelodiasMario.Playback.Persistence.Messaging;

public sealed record OutboxEntry(long Version, Guid EventId, string Channel, string EventName, string? CommandJson);
