using DC_bot.Interface.Service.Persistence.Guilds;
using DC_bot.Interface.Service.Persistence.MobileApps;
using DC_bot.Interface.Service.Persistence.Models.MobileApps;
using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Core.Guilds.Models;

namespace DC_bot.Repositories.Guilds;

/// <summary>
/// Bridges existing membership and premium storage until the Identity database is ready.
/// </summary>
public sealed class LegacyGuildAccessRepository : IGuildAccessRepository
{
    private readonly IMobileAppUserRepository _users;
    private readonly Func<IGuildDataRepository> _resolveGuilds;

    public LegacyGuildAccessRepository(
        IMobileAppUserRepository users,
        Func<IGuildDataRepository> resolveGuilds)
    {
        _users = users;
        _resolveGuilds = resolveGuilds;
    }

    public async Task<IReadOnlyList<GuildMembership>> GetGuildsForUserAsync(
        ulong discordUserId,
        CancellationToken cancellationToken)
    {
        var guilds = await _users.GetGuildsForUserAsync(discordUserId, cancellationToken);

        return guilds.Select(MapMembership).ToArray();
    }

    public async Task<GuildMembership?> GetGuildForUserAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken)
    {
        var guild = await _users.GetGuildForUserAsync(discordUserId, guildId, cancellationToken);

        return guild is null ? null : MapMembership(guild);
    }

    public Task<bool> HasGuildAccessAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken)
    {
        return _users.HasGuildAccessAsync(discordUserId, guildId, cancellationToken);
    }

    public Task<bool> IsPremiumAsync(ulong guildId, CancellationToken cancellationToken)
    {
        // Legacy callers resolve premium storage only after membership has been accepted.
        return _resolveGuilds().IsPremiumAsync(guildId, cancellationToken);
    }

    private static GuildMembership MapMembership(MobileAppUserGuildRecord guild)
    {
        return new GuildMembership(
            guild.GuildId,
            guild.Name,
            guild.IconHash,
            guild.Permissions,
            guild.IsOwner,
            guild.LastSeenAtUtc);
    }
}
