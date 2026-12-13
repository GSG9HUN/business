using DC_bot.Db;
using DC_bot.Entities.Guilds;
using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Playback.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace DC_bot.Repositories.Guilds;

/// <summary>
/// Temporary Identity adapter for the existing shared database. It owns premium writes,
/// but never changes persistent voice preferences.
/// </summary>
internal sealed class GuildIdentityRepository : IGuildRepository
{
    private readonly IDbContextFactory<BotDbContext> _dbContextFactory;

    internal GuildIdentityRepository(IDbContextFactory<BotDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task EnsureGuildExistsAsync(
        ulong guildId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        await GuildDataBootstrapper.EnsureExistsAsync(dbContext, guildId, cancellationToken);
    }

    public async Task<bool> IsPremiumAsync(
        ulong guildId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await GuildPremiumQuery.IsActiveAsync(dbContext, guildId, cancellationToken);
    }

    public async Task UpsertPremiumAsync(
        ulong guildId,
        bool isPremium,
        DateTimeOffset? premiumUntilUtc,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var guild = await dbContext.GuildData
            .FirstOrDefaultAsync(entity => entity.GuildId == guildId, cancellationToken);

        if (guild is null)
        {
            guild = new GuildDataEntity
            {
                GuildId = guildId,
                IsPremium = isPremium,
                PremiumUntilUtc = premiumUntilUtc,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            };

            dbContext.GuildData.Add(guild);

            var inserted = await PostgreSqlConcurrencyHelper.SaveChangesIgnoringUniqueViolationAsync(
                dbContext,
                cancellationToken);

            if (inserted)
            {
                return;
            }

            guild = await dbContext.GuildData
                .FirstAsync(entity => entity.GuildId == guildId, cancellationToken);
        }

        guild.IsPremium = isPremium;
        guild.PremiumUntilUtc = premiumUntilUtc;
        guild.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
