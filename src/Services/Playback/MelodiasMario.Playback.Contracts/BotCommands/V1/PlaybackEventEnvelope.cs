namespace MelodiasMario.Playback.Contracts.BotCommands.V1;

public sealed record PlaybackEventEnvelope(
    Guid EventId,
    long Version,
    string Channel,
    string EventName,
    BotCommandContract? Command,
    string? PayloadJson = null,
    long? StreamVersion = null
);
