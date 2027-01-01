using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence.Guilds;

/// <summary>
/// Owns guild entitlement and membership reads in the Identity database.
/// </summary>
public sealed class GuildRepository : IGuildRepository, IGuildAccessRepository, IPlaylistAccessReader
{
    private readonly IDbContextFactory<IdentityDbContext> _dbContextFactory;

    public GuildRepository(IDbContextFactory<IdentityDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    /// <summary>Read membership and entitlement in one database statement without creating missing guilds.</summary>
    public async Task<(bool Premium, bool Member, DateTimeOffset? Until)?> ReadPlaylistAccessAsync(
        ulong guildId, ulong userId, CancellationToken cancellationToken)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var access = await db.GuildData.AsNoTracking().Where(item => item.GuildId == guildId)
            .Select(item => new
            {
                item.IsPremium,
                item.PremiumUntilUtc,
                Member = db.UserGuilds.Any(member => member.GuildId == guildId && member.DiscordUserId == userId)
            })
            .SingleOrDefaultAsync(cancellationToken);

        return access is null ? null : (access.IsPremium, access.Member, access.PremiumUntilUtc);
    }

    public async Task EnsureGuildExistsAsync(
        ulong guildId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO guild_data (guild_id)
            VALUES ({(decimal)guildId})
            ON CONFLICT (guild_id) DO NOTHING
            """,
            cancellationToken);
    }

    public async Task<bool> IsPremiumAsync(
        ulong guildId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;

        return await dbContext.GuildData.AnyAsync(
            guild => guild.GuildId == guildId
                && guild.IsPremium
                && (guild.PremiumUntilUtc == null || guild.PremiumUntilUtc > now),
            cancellationToken);
    }

    public async Task UpsertPremiumAsync(
        ulong guildId,
        bool isPremium,
        DateTimeOffset? premiumUntilUtc,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO guild_data (guild_id, is_premium, premium_until_utc, updated_at_utc)
            VALUES ({(decimal)guildId}, {isPremium}, {premiumUntilUtc}, now())
            ON CONFLICT (guild_id) DO UPDATE SET
                is_premium = EXCLUDED.is_premium,
                premium_until_utc = EXCLUDED.premium_until_utc,
                updated_at_utc = EXCLUDED.updated_at_utc
            """,
            cancellationToken);
    }

    public async Task<IReadOnlyList<GuildMembership>> GetGuildsForUserAsync(
        ulong discordUserId,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await ProjectMemberships(dbContext.UserGuilds.AsNoTracking()
                .Where(membership => membership.DiscordUserId == discordUserId)
                .OrderBy(membership => membership.GuildId))
            .ToListAsync(cancellationToken);
    }

    public async Task<GuildMembership?> GetGuildForUserAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await ProjectMemberships(dbContext.UserGuilds.AsNoTracking()
                .Where(membership => membership.DiscordUserId == discordUserId
                    && membership.GuildId == guildId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> HasGuildAccessAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.UserGuilds.AnyAsync(
            membership => membership.DiscordUserId == discordUserId && membership.GuildId == guildId,
            cancellationToken);
    }

    private static IQueryable<GuildMembership> ProjectMemberships(IQueryable<UserGuildEntity> memberships)
    {
        return memberships.Select(membership => new GuildMembership(
            membership.GuildId,
            membership.Name,
            membership.IconHash,
            membership.Permissions,
            membership.IsOwner,
            membership.LastSeenAtUtc));
    }
}
