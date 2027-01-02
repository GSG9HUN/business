using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Persistence.Database;
using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence.Guilds;

/// <summary>Reads revision and active premium projections in the same PostgreSQL statement.</summary>
public sealed class GuildRealtimeRevisionReader(IDbContextFactory<IdentityDbContext> identityDbContextFactory)
    : IGuildRealtimeRevisionReader
{
    /// <inheritdoc />
    public async Task<Dictionary<ulong, (long Version, string PremiumGuilds, long MembershipVersion)>> ReadAsync(
        ulong[] userIds,
        CancellationToken cancellationToken
    )
    {
        await using var db = await identityDbContextFactory.CreateDbContextAsync(cancellationToken);
        var ids = userIds.Select(userId => (decimal)userId)
            .ToArray();

        // Start from the requested identifiers so even users with no revision or membership get a baseline.
        var requested = db.CurrentRole().Select(role => Pg.UserId(ids))
            .Distinct();
        var activeGuilds = db.GuildData.AsNoTracking()
            .Where(guild => guild.IsPremium
                && (guild.PremiumUntilUtc == null || guild.PremiumUntilUtc > DateTimeOffset.UtcNow));
        var premiumByUser = db.UserGuilds.AsNoTracking()
            .Where(member => ids.Contains((decimal)member.DiscordUserId))
            .Join(
                activeGuilds,
                member => member.GuildId,
                guild => guild.GuildId,
                (member, guild) => new { UserId = (decimal)member.DiscordUserId, guild.GuildId }
            )
            .GroupBy(member => member.UserId)
            .Select(group => new
            {
                UserId = group.Key,
                Guilds = string.Join(
                    ",",
                    group.OrderBy(member => member.GuildId)
                        .Select(member => ((decimal)member.GuildId).ToString())
                )
            });

        var revisions = requested.LeftJoin(
            db.GuildListRevisions.AsNoTracking(),
            userId => userId,
            revision => revision.UserId,
            (userId, revision) => new
            {
                UserId = userId,
                Version = (long?)revision!.Version ?? 0L,
                MembershipVersion = (long?)revision.MembershipVersion ?? 0L
            }
        );

        var snapshots = revisions.LeftJoin(
            premiumByUser,
            revision => revision.UserId,
            premium => premium.UserId,
            (revision, premium) => new { revision.UserId, revision.Version, revision.MembershipVersion, premium!.Guilds }
        );

        return await snapshots.ToDictionaryAsync(
            row => (ulong)row.UserId,
            row => (row.Version, row.Guilds ?? string.Empty, row.MembershipVersion),
            cancellationToken
        );
    }
}
