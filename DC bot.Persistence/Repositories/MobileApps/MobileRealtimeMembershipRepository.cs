using DC_bot.Db;
using DC_bot.Entities.MobileApps;
using Microsoft.EntityFrameworkCore;

namespace DC_bot.Repositories.MobileApps;

/// <summary>
/// Reads and mutates mobile realtime membership state using short-lived contexts from the injected EF factory.
/// </summary>
/// <param name = "dbContextFactory">The injected factory used to create a fresh context for each operation or transaction attempt.</param>
public class MobileRealtimeMembershipRepository(
    IDbContextFactory<BotDbContext> dbContextFactory)
{

    /// <summary>Records or refreshes one connection and guild subscription.</summary>
    public async Task UpsertGuildMembershipAsync(
        string connectionId,
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var existing = await dbContext.MobileRealtimeGuildMemberships.FirstOrDefaultAsync(membership => membership.ConnectionId == connectionId
            && membership.GuildId == guildId, cancellationToken);

        if (existing is null)
        {
            dbContext.MobileRealtimeGuildMemberships.Add(new MobileRealtimeGuildMembershipEntity { ConnectionId = connectionId, DiscordUserId = discordUserId, GuildId = guildId, JoinedAtUtc = DateTimeOffset.UtcNow });
        }
        else
        {
            existing.DiscordUserId = discordUserId;
            existing.JoinedAtUtc = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Removes a subscription belonging to the authenticated user.</summary>
    public async Task RemoveGuildMembershipAsync(
        string connectionId,
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await dbContext.MobileRealtimeGuildMemberships.Where(membership => membership.ConnectionId == connectionId
            && membership.DiscordUserId == discordUserId
            && membership.GuildId == guildId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    /// <summary>Drops every subscription for a disconnected client.</summary>
    public async Task RemoveConnectionMembershipsAsync(string connectionId, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await dbContext.MobileRealtimeGuildMemberships.Where(membership => membership.ConnectionId == connectionId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    /// <summary>Limits the result to distinct subscribers who still have guild access.</summary>
    public async Task<IReadOnlyList<ulong>> GetAuthorizedSubscribedUserIdsAsync(
        ulong guildId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.MobileRealtimeGuildMemberships.AsNoTracking()
            .Where(membership => membership.GuildId == guildId)
            .Join(dbContext.UserGuilds.AsNoTracking(), membership => new { membership.DiscordUserId, membership.GuildId }, access => new { access.DiscordUserId, access.GuildId }, (membership, _) => membership.DiscordUserId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
