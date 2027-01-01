namespace MelodiasMario.Identity.Core.Guilds.Models;

/// <summary>Complete installation snapshot before membership validation.</summary>
public sealed record GuildRoster(
    string Name,
    string? IconHash,
    ulong OwnerId,
    IReadOnlyDictionary<ulong, ulong> PermissionsByUser
);
