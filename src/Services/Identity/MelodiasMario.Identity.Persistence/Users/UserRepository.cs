using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Authentication.Models;
using MelodiasMario.Identity.Core.Users;
using MelodiasMario.Identity.Core.Users.Models;
using MelodiasMario.Identity.Persistence.Database;
using MelodiasMario.Identity.Persistence.Guilds;
using MelodiasMario.Identity.Persistence.Profile;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence.Users;

/// <summary>
/// Stores the user's Discord identity and reconciles memberships against known guilds.
/// </summary>
public sealed class UserRepository : IUserRepository, ILoginUserRepository, IRequesterNameReader
{
    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<ulong, string>> GetNamesAsync(ulong[] userIds, CancellationToken cancellationToken)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var users = await db.MobileAppUsers.AsNoTracking()
            .Where(user => userIds.Contains(user.DiscordUserId))
            .Select(user => new { user.DiscordUserId, user.GlobalName, user.Username })
            .ToListAsync(cancellationToken);
        return users.ToDictionary(user => user.DiscordUserId,
            user => RequesterName.Plain(user.GlobalName) ?? RequesterName.Plain(user.Username) ?? string.Empty);
    }

    private readonly IDbContextFactory<IdentityDbContext> _dbContextFactory;

    public UserRepository(IDbContextFactory<IdentityDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task<UserProfile?> GetUserAsync(
        ulong discordUserId,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.MobileAppUsers
            .AsNoTracking()
            .Where(user => user.DiscordUserId == discordUserId)
            .Select(user => new UserProfile(
                user.DiscordUserId,
                user.Username,
                user.GlobalName,
                user.AvatarHash,
                user.CreatedAtUtc,
                user.LastLoginAtUtc))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task SynchronizeAsync(
        DiscordLoginIdentity identity,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        await UpsertUserAsync(dbContext, identity.User, cancellationToken);
        await ProfileSettingsRepository.EnsureExistsAsync(
            dbContext,
            identity.User.DiscordUserId,
            cancellationToken);
        await SynchronizeGuildsAsync(
            dbContext,
            identity.User.DiscordUserId,
            identity.Guilds,
            cancellationToken);
    }

    private static async Task UpsertUserAsync(
        IdentityDbContext dbContext,
        DiscordLoginUser user,
        CancellationToken cancellationToken)
    {
        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO mobile_app_users (discord_user_id, username, global_name, avatar_hash)
            VALUES ({(decimal)user.DiscordUserId}, {user.Username}, {user.GlobalName}, {user.Avatar})
            ON CONFLICT (discord_user_id) DO UPDATE SET
                username = EXCLUDED.username,
                global_name = EXCLUDED.global_name,
                avatar_hash = EXCLUDED.avatar_hash,
                last_login_at_utc = now()
            """,
            cancellationToken);
    }

    private static async Task SynchronizeGuildsAsync(
        IdentityDbContext dbContext,
        ulong discordUserId,
        IReadOnlyList<DiscordLoginGuild> guilds,
        CancellationToken cancellationToken)
    {
        var incomingGuilds = guilds
            .GroupBy(guild => guild.GuildId)
            .ToDictionary(group => group.Key, group => group.Last());

        var incomingGuildIds = incomingGuilds.Keys.ToArray();

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Serialize reconciliation for this user; never treat an unknown guild as a membership.
        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM mobile_app_users WHERE discord_user_id = {(decimal)discordUserId} FOR NO KEY UPDATE",
            cancellationToken);

        // Lock the participating guilds until commit. A concurrent bot removal must
        // either finish before this read or delete the memberships after this login.
        var ids = incomingGuildIds.Select(id => (decimal)id).ToArray();
        var rows = await dbContext.Database.SqlQuery<decimal>($"""
            SELECT guild_id AS "Value" FROM public.guild_data
            WHERE bot_present AND guild_id = ANY({ids})
            ORDER BY guild_id FOR SHARE
            """).ToListAsync(cancellationToken);
        var knownGuildIds = rows.Select(id => (ulong)id).ToArray();

        var knownGuildIdSet = knownGuildIds.ToHashSet();
        var existingMemberships = await dbContext.UserGuilds
            .Where(membership => membership.DiscordUserId == discordUserId)
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;

        foreach (var membership in existingMemberships)
        {
            if (!knownGuildIdSet.Contains(membership.GuildId))
            {
                dbContext.UserGuilds.Remove(membership);

                continue;
            }

            ApplyGuildMetadata(membership, incomingGuilds[membership.GuildId], now);
        }

        var existingGuildIds = existingMemberships.Select(membership => membership.GuildId).ToHashSet();

        foreach (var guildId in knownGuildIds)
        {
            if (existingGuildIds.Contains(guildId))
            {
                continue;
            }

            var membership = new UserGuildEntity
            {
                DiscordUserId = discordUserId,
                GuildId = guildId
            };

            ApplyGuildMetadata(membership, incomingGuilds[guildId], now);

            dbContext.UserGuilds.Add(membership);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static void ApplyGuildMetadata(
        UserGuildEntity membership,
        DiscordLoginGuild guild,
        DateTimeOffset now)
    {
        membership.Permissions = guild.Permissions;
        membership.IsOwner = guild.IsOwner;
        membership.Name = guild.Name;
        membership.IconHash = guild.IconHash;
        membership.LastSeenAtUtc = now;
    }
}
