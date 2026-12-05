namespace MelodiasMario.Identity.Core.Guilds.Models;

/// <summary>
/// A persisted guild membership visible to one mobile user.
/// </summary>
public sealed record GuildMembership(
    ulong GuildId,
    string Name,
    string? IconHash,
    ulong Permissions,
    bool IsOwner,
    DateTimeOffset LastSeenAtUtc);
