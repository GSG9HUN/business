using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Core.Guilds.Models;

namespace MelodiasMario.InternalHttp.IntegrationTests;

internal sealed class FixtureGuildAccessRepository : IGuildAccessRepository
{
    public Task<bool> HasGuildAccessAsync(ulong discordUserId, ulong guildId, CancellationToken cancellationToken)
    {
        return Task.FromResult(discordUserId == 42 && guildId is 123 or 456);
    }

    public Task<bool> IsPremiumAsync(ulong guildId, CancellationToken cancellationToken)
    {
        return Task.FromResult(guildId == 123);
    }

    public Task<IReadOnlyList<GuildMembership>> GetGuildsForUserAsync(ulong discordUserId, CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<GuildMembership>>(Array.Empty<GuildMembership>());
    }

    public Task<GuildMembership?> GetGuildForUserAsync(ulong discordUserId, ulong guildId, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }
}
