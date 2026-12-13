using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Users;

namespace DC_bot.Interface.Service.Persistence.MobileApps;

/// <summary>Read-only projection used by the transitional API while it still hosts local guild access checks.</summary>
public interface IMobileAppUserRepository : IUserRepository
{
    Task<IReadOnlyList<GuildMembership>> GetGuildsForUserAsync(ulong discordUserId, CancellationToken cancellationToken);
    Task<GuildMembership?> GetGuildForUserAsync(ulong discordUserId, ulong guildId, CancellationToken cancellationToken);
    Task<bool> HasGuildAccessAsync(ulong discordUserId, ulong guildId, CancellationToken cancellationToken);
}
