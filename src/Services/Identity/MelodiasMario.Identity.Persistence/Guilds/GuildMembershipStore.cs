using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Persistence.Database;
using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence.Guilds;

/// <summary>Serializes bot installation changes with OAuth login and fences superseded snapshots.</summary>
public sealed class GuildMembershipStore(IDbContextFactory<IdentityDbContext> factory) : IGuildMembershipStore
{
    /// <inheritdoc />
    public async Task<ulong[]> ActiveGuildsAsync(CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.GuildData.AsNoTracking()
            .Where(guild => guild.BotPresent)
            .Select(guild => guild.GuildId)
            .ToArrayAsync(ct);
    }

    /// <inheritdoc />
    public async Task<long> BeginAsync(ulong guildId, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockGuildAsync(db, guildId, ct);

        var (guild, inserted) = await db.GetOrInsertAsync(
            row => row.GuildId == guildId,
            new GuildDataEntity { GuildId = guildId, BotPresent = false, MembershipGeneration = 1 },
            GuildRepository.PrimaryKey,
            ct
        );

        if (!inserted)
        {
            guild.MembershipGeneration = checked(guild.MembershipGeneration + 1);
            await db.SaveChangesAsync(ct);
        }

        await transaction.CommitAsync(ct);
        return guild.MembershipGeneration;
    }

    /// <inheritdoc />
    public async Task<bool> RemoveAsync(ulong guildId, long generation, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        await LockGuildAsync(db, guildId, ct);

        if (!await ClaimAsync(db, guildId, generation, present: false, ct))
        {
            return false;
        }

        await db.UserGuilds.Where(membership => membership.GuildId == guildId)
            .ExecuteDeleteAsync(ct);

        await transaction.CommitAsync(ct);
        return true;
    }

    /// <inheritdoc />
    public async Task<bool> ReplaceAsync(
        ulong guildId,
        long generation,
        string name,
        string? iconHash,
        ulong ownerId,
        IReadOnlyDictionary<ulong, ulong> permissionsByUser,
        CancellationToken ct
    )
    {
        var ids = permissionsByUser.Keys.ToArray();
        await using var db = await factory.CreateDbContextAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        await LockGuildAsync(db, guildId, ct);

        if (!await ClaimAsync(db, guildId, generation, present: true, ct))
        {
            return false;
        }

        // Only registered mobile users may become members. The guild lock fences concurrent OAuth reconciliation.
        var registered = await db.MobileAppUsers.AsNoTracking()
            .Where(user => ids.Contains(user.DiscordUserId))
            .OrderBy(user => user.DiscordUserId)
            .Select(user => user.DiscordUserId)
            .ToListAsync(ct);
        var memberships = await db.UserGuilds.Where(member => member.GuildId == guildId && ids.Contains(member.DiscordUserId))
            .ToDictionaryAsync(member => member.DiscordUserId, ct);
        var now = DateTimeOffset.UtcNow;

        foreach (var userId in registered)
        {
            var permissions = permissionsByUser[userId];
            var isOwner = userId == ownerId;

            if (!memberships.TryGetValue(userId, out var member))
            {
                member = new UserGuildEntity { DiscordUserId = userId, GuildId = guildId };
                db.UserGuilds.Add(member);
            }
            else if (member.Name == name
                && member.IconHash == iconHash
                && member.Permissions == permissions
                && member.IsOwner == isOwner)
            {
                continue;
            }

            member.Name = name;
            member.IconHash = iconHash;
            member.Permissions = permissions;
            member.IsOwner = isOwner;
            member.LastSeenAtUtc = now;
        }

        await db.SaveChangesAsync(ct);
        await db.UserGuilds.Where(member => member.GuildId == guildId && !ids.Contains(member.DiscordUserId))
            .ExecuteDeleteAsync(ct);

        await transaction.CommitAsync(ct);
        return true;
    }

    /// <summary>Coordinates exclusive roster writes with the shared locks held during OAuth reconciliation.</summary>
    private static Task LockGuildAsync(IdentityDbContext db, ulong guildId, CancellationToken ct)
    {
        var key = unchecked((long)guildId);
        return db.CurrentRole().Select(role => Pg.TransactionLock(key) != null)
            .SingleAsync(ct);
    }

    /// <summary>Consumes a generation exactly once within the transaction that changes the roster.</summary>
    private static async Task<bool> ClaimAsync(
        IdentityDbContext db,
        ulong guildId,
        long generation,
        bool present,
        CancellationToken ct
    )
    {
        var changed = await db.GuildData.Where(guild => guild.GuildId == guildId && guild.MembershipGeneration == generation)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(guild => guild.BotPresent, present)
                    .SetProperty(guild => guild.MembershipGeneration, guild => guild.MembershipGeneration + 1),
                ct
            );

        return changed == 1;
    }
}
