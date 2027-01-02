using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Persistence.Database;
using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence;

/// <summary>Captures active guild entitlements against the PostgreSQL statement clock.</summary>
public sealed class PlaybackEntitlementReader(IDbContextFactory<IdentityDbContext> identityDbContextFactory)
    : IPlaybackEntitlementReader
{
    /// <inheritdoc />
    public async Task<(DateTimeOffset Captured, IReadOnlyList<(ulong GuildId, DateTimeOffset? Until)> Grants)> ReadPremiumAsync(
        CancellationToken cancellationToken
    )
    {
        await using var dbContext = await identityDbContextFactory.CreateDbContextAsync(cancellationToken);
        // Keep the database timestamp even when no premium guild qualifies.
        var rows = await dbContext.GuildData.AsNoTracking()
            .Where(guild => guild.IsPremium
                && (guild.PremiumUntilUtc == null || guild.PremiumUntilUtc > Pg.StatementTime()))
            .DefaultIfEmpty()
            .Select(guild => new
            {
                Captured = Pg.StatementTime(),
                GuildId = (ulong?)guild!.GuildId,
                guild.PremiumUntilUtc
            })
            .ToListAsync(cancellationToken);

        var grants = rows.Where(row => row.GuildId.HasValue)
            .Select(row => (row.GuildId.GetValueOrDefault(), row.PremiumUntilUtc))
            .ToArray();

        return (rows.First().Captured, grants);
    }
}
