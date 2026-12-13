namespace MelodiasMario.Playback.Contracts.BotCommands.V1;

public sealed record BotCommandContract(
    string CommandId, ulong GuildId, ulong UserId, string Type, string State,
    string? ErrorMessage, DateTimeOffset CreatedAtUtc, DateTimeOffset? ClaimedAtUtc,
    DateTimeOffset? CompletedAtUtc, string? ResultJson);
