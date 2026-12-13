namespace MelodiasMario.Playback.Contracts.BotCommands.V1;

public sealed record SubmitBotCommand(ulong GuildId, ulong UserId, string Type, string? PayloadJson, string? Key);
