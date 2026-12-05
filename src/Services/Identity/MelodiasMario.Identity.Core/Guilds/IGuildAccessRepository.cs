using MelodiasMario.Identity.Core.Guilds.Models;

namespace MelodiasMario.Identity.Core.Guilds;

/// <summary>
/// Reads a user's persisted guild memberships and current guild entitlement.
/// </summary>
public interface IGuildAccessRepository
{
    Task<IReadOnlyList<GuildMembership>> GetGuildsForUserAsync(
        ulong discordUserId,
        CancellationToken cancellationToken);

    Task<GuildMembership?> GetGuildForUserAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken);

    Task<bool> HasGuildAccessAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken);

    Task<bool> IsPremiumAsync(ulong guildId, CancellationToken cancellationToken);
}
