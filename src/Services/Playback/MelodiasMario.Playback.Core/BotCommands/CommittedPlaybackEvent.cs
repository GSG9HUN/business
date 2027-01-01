namespace MelodiasMario.Playback.Core.BotCommands;

/// <summary>Describes a committed state change or a command transition with its private input removed.</summary>
public sealed record CommittedPlaybackEvent(
    Guid EventId,
    long Version,
    string Channel,
    string EventName,
    BotControlCommandRecord? Command,
    string? PayloadJson,
    long? StreamVersion,
    string? OriginOperationId
);
