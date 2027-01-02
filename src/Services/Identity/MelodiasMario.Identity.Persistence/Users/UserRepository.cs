using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Authentication.Models;
using MelodiasMario.Identity.Core.Users;
using MelodiasMario.Identity.Core.Users.Models;
using MelodiasMario.Identity.Persistence.Database;
using MelodiasMario.Identity.Persistence.Guilds;
using MelodiasMario.Identity.Persistence.Profile;
using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence.Users;

/// <summary>
/// Stores the user's Discord identity and reconciles memberships against known guilds.
/// </summary>
public sealed class UserRepository : IUserRepository, ILoginUserRepository, IRequesterNameReader
{
    private const string PrimaryKey = "mobile_app_users_pkey";
    private const int HighPartShift = 32;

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

    /// <inheritdoc />
    public async Task<UserProfile?> GetUserAsync(ulong discordUserId, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.MobileAppUsers.AsNoTracking()
            .Where(user => user.DiscordUserId == discordUserId)
            .Select(user => new UserProfile(
                user.DiscordUserId,
                user.Username,
                user.GlobalName,
                user.AvatarHash,
                user.CreatedAtUtc,
                user.LastLoginAtUtc
            ))
            .SingleOrDefaultAsync(cancellationToken);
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

    /// <summary>Updates an existing login or inserts the first profile, retrying a concurrent first login.</summary>
    private static async Task UpsertUserAsync(IdentityDbContext dbContext, DiscordLoginUser user, CancellationToken cancellationToken)
    {
        var users = dbContext.MobileAppUsers.Where(row => row.DiscordUserId == user.DiscordUserId);

        bool inserted;

        do
        {
            var updated = await UpdateLoginAsync(users, user, cancellationToken);

            if (updated != 0)
            {
                return;
            }

            var profile = new MobileAppUserEntity
            {
                DiscordUserId = user.DiscordUserId,
                Username = user.Username,
                GlobalName = user.GlobalName,
                AvatarHash = user.Avatar
            };

            inserted = await dbContext.TryInsertAsync(profile, PrimaryKey, cancellationToken);
        } while (!inserted);
    }

    /// <summary>Replaces all Discord profile fields from the same login, including cleared names or avatars.</summary>
    private static Task<int> UpdateLoginAsync(
        IQueryable<MobileAppUserEntity> users,
        DiscordLoginUser user,
        CancellationToken cancellationToken
    )
    {
        return users.ExecuteUpdateAsync(
            setters => setters.SetProperty(row => row.Username, user.Username)
                .SetProperty(row => row.GlobalName, user.GlobalName)
                .SetProperty(row => row.AvatarHash, user.Avatar)
                .SetProperty(row => row.LastLoginAtUtc, row => DateTimeOffset.UtcNow),
            cancellationToken
        );
    }

    /// <summary>Serializes one user's logins and holds shared guild locks until the membership transaction commits.</summary>
    private static async Task SynchronizeGuildsAsync(
        IdentityDbContext dbContext,
        ulong discordUserId,
        IReadOnlyList<DiscordLoginGuild> guilds,
        CancellationToken cancellationToken
    )
    {
        var incomingGuilds = guilds.GroupBy(guild => guild.GuildId)
            .ToDictionary(group => group.Key, group => group.Last());
        var incomingGuildIds = incomingGuilds.Keys.ToArray();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var high = unchecked((int)(discordUserId >> HighPartShift));
        var low = unchecked((int)discordUserId);
        await dbContext.CurrentRole().Select(role => Pg.PairLock(high, low) != null)
            .SingleAsync(cancellationToken);

        await LockGuildsAsync(dbContext, incomingGuildIds, cancellationToken);

        // A separate READ COMMITTED statement sees any bot removal that completed while waiting for the lock.
        var knownGuildIds = await dbContext.GuildData.AsNoTracking()
            .Where(guild => guild.BotPresent && incomingGuildIds.Contains(guild.GuildId))
            .OrderBy(guild => guild.GuildId)
            .Select(guild => guild.GuildId)
            .ToArrayAsync(cancellationToken);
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

    /// <summary>Uses the same one-key lock space as the bot roster writer. Signed conversion preserves all ID bits.</summary>
    private static async Task LockGuildsAsync(IdentityDbContext db, ulong[] guildIds, CancellationToken cancellationToken)
    {
        var keys = guildIds.Select(id => unchecked((long)id))
            .ToArray();
        await db.CurrentRole().Select(role => Pg.LockKey(keys))
            .Distinct()
            .OrderBy(key => key)
            .Select(key => Pg.SharedLock(key) != null)
            .ToListAsync(cancellationToken);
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
