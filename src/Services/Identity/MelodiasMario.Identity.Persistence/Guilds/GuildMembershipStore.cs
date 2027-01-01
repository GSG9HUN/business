using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence.Guilds;

/// <summary>Serializes bot installation changes with OAuth login and fences superseded snapshots.</summary>
public sealed class GuildMembershipStore(IDbContextFactory<IdentityDbContext> factory) : IGuildMembershipStore
{
    /// <inheritdoc />
    public async Task<ulong[]> ActiveGuildsAsync(CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var ids = await db.Database.SqlQueryRaw<decimal>(
            """SELECT guild_id AS "Value" FROM public.guild_data WHERE bot_present""").ToListAsync(ct);
        return ids.Select(id => (ulong)id).ToArray();
    }

    /// <inheritdoc />
    public async Task<long> BeginAsync(ulong guildId, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var versions = await db.Database.SqlQuery<long>($"""
            INSERT INTO public.guild_data AS g (guild_id, bot_present, membership_generation)
            VALUES ({(decimal)guildId}, false, 1)
            ON CONFLICT (guild_id) DO UPDATE SET membership_generation = g.membership_generation + 1
            RETURNING membership_generation AS "Value"
            """).ToListAsync(ct);
        return versions.Single();
    }

    /// <inheritdoc />
    public async Task<bool> RemoveAsync(ulong guildId, long generation, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (!await ClaimAsync(db, guildId, generation, false, ct))
        {
            return false;
        }

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM public.user_guilds WHERE guild_id = {(decimal)guildId}", ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    /// <inheritdoc />
    public async Task<bool> ReplaceAsync(
        ulong guildId, long generation, string name, string? iconHash, ulong ownerId,
        IReadOnlyDictionary<ulong, ulong> permissionsByUser, CancellationToken ct)
    {
        var ids = new decimal[permissionsByUser.Count];
        var permissions = new decimal[ids.Length];
        var index = 0;
        foreach (var (id, flags) in permissionsByUser)
        {
            ids[index] = id;
            permissions[index++] = flags;
        }

        await using var db = await factory.CreateDbContextAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (!await ClaimAsync(db, guildId, generation, true, ct))
        {
            return false;
        }

        // Do not create mobile identities for Discord members. Only the intersection is stored.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO public.user_guilds AS m
                (discord_user_id, guild_id, name, icon_hash, permissions, is_owner, last_seen_at_utc)
            SELECT u.discord_user_id, {(decimal)guildId}, {name}, {iconHash}::text, v.flags,
                   u.discord_user_id = {(decimal)ownerId}, now()
            FROM unnest({ids}::numeric[], {permissions}::numeric[]) AS v(user_id, flags)
            JOIN public.mobile_app_users u ON u.discord_user_id = v.user_id
            ORDER BY u.discord_user_id
            ON CONFLICT (discord_user_id, guild_id) DO UPDATE SET
                name = EXCLUDED.name, icon_hash = EXCLUDED.icon_hash,
                permissions = EXCLUDED.permissions, is_owner = EXCLUDED.is_owner, last_seen_at_utc = now()
            WHERE (m.name, m.icon_hash, m.permissions, m.is_owner)
                IS DISTINCT FROM (EXCLUDED.name, EXCLUDED.icon_hash, EXCLUDED.permissions, EXCLUDED.is_owner)
            """, ct);

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DELETE FROM public.user_guilds m
            WHERE m.guild_id = {(decimal)guildId}
                AND NOT EXISTS (SELECT 1 FROM unnest({ids}::numeric[]) AS v(id) WHERE v.id = m.discord_user_id)
            """, ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    // Consume a generation exactly once, inside the same transaction as the roster change.
    private static async Task<bool> ClaimAsync(
        IdentityDbContext db, ulong guildId, long generation, bool present, CancellationToken ct)
    {
        return await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE public.guild_data
            SET bot_present = {present}, membership_generation = membership_generation + 1
            WHERE guild_id = {(decimal)guildId} AND membership_generation = {generation}
            """, ct) == 1;
    }
}
