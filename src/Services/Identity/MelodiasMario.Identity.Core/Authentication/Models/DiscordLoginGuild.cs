namespace MelodiasMario.Identity.Core.Authentication.Models;

/// <summary>
/// A guild visible to the authenticated Discord user.
/// </summary>
public sealed record DiscordLoginGuild(
    ulong GuildId,
    string Name,
    string? IconHash,
    ulong Permissions,
    bool IsOwner);
