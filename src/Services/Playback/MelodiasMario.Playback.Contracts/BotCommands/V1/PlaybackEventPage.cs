namespace MelodiasMario.Playback.Contracts.BotCommands.V1;

/// <summary>
/// Represents a consistent page of committed playback events.
/// </summary>
public sealed record PlaybackEventPage(
    ulong GuildId,
    long Head,
    IReadOnlyList<PlaybackEventEnvelope> Events,
    long PlaybackVersion = 0,
    long QueueVersion = 0
);
