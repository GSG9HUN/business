using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Persistence.Database;
using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence.Guilds;

/// <summary>
/// Owns guild entitlement and membership reads in the Identity database.
/// </summary>
public sealed class GuildRepository : IGuildRepository, IGuildAccessRepository, IPlaylistAccessReader
{
    /// <summary>Unique key shared by concurrent guild initialization paths.</summary>
    internal const string PrimaryKey = "guild_data_pkey";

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

    /// <inheritdoc />
    public async Task EnsureGuildExistsAsync(ulong guildId, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        if (!await db.GuildData.AnyAsync(guild => guild.GuildId == guildId, cancellationToken))
        {
            await db.TryInsertAsync(new GuildDataEntity { GuildId = guildId }, PrimaryKey, cancellationToken);
        }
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

    /// <inheritdoc />
    public async Task UpsertPremiumAsync(
        ulong guildId,
        bool isPremium,
        DateTimeOffset? premiumUntilUtc,
        CancellationToken cancellationToken = default
    )
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var guilds = db.GuildData.Where(guild => guild.GuildId == guildId);
        var guild = new GuildDataEntity { GuildId = guildId, IsPremium = isPremium, PremiumUntilUtc = premiumUntilUtc };

        bool inserted;

        do
        {
            var updated = await UpdatePremiumAsync(guilds, isPremium, premiumUntilUtc, cancellationToken);

            if (updated != 0)
            {
                return;
            }

            inserted = await db.TryInsertAsync(guild, PrimaryKey, cancellationToken);
        } while (!inserted);
    }

    /// <summary>Writes the flag and expiry together so concurrent requests cannot mix two entitlements.</summary>
    private static Task<int> UpdatePremiumAsync(
        IQueryable<GuildDataEntity> guilds,
        bool isPremium,
        DateTimeOffset? premiumUntilUtc,
        CancellationToken cancellationToken
    )
    {
        return guilds.ExecuteUpdateAsync(
            setters => setters.SetProperty(row => row.IsPremium, isPremium)
                .SetProperty(row => row.PremiumUntilUtc, premiumUntilUtc)
                .SetProperty(row => row.UpdatedAtUtc, row => DateTimeOffset.UtcNow),
            cancellationToken
        );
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

    /// <inheritdoc />
    public async Task<GuildMembership?> GetGuildForUserAsync(ulong discordUserId, ulong guildId, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var memberships = dbContext.UserGuilds.AsNoTracking()
            .Where(membership => membership.DiscordUserId == discordUserId && membership.GuildId == guildId);

        return await ProjectMemberships(memberships).SingleOrDefaultAsync(cancellationToken);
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
