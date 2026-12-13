namespace MelodiasMario.Playback.Contracts.BotCommands.V1;

public sealed record PlaybackEventPage(ulong GuildId, long Head, IReadOnlyList<PlaybackEventEnvelope> Events);
