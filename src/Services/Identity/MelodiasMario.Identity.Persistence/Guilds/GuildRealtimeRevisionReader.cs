using MelodiasMario.Identity.Persistence.Database;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MelodiasMario.Identity.Persistence.Guilds;

public sealed class GuildRealtimeRevisionReader(IDbContextFactory<IdentityDbContext> identityDbContextFactory)
{
    public async Task<Dictionary<ulong, (long Version, string PremiumGuilds, long MembershipVersion)>> ReadAsync(
        ulong[] userIds,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await identityDbContextFactory.CreateDbContextAsync(cancellationToken);

        await dbContext.Database.OpenConnectionAsync(cancellationToken);

        await using var command = dbContext.Database.GetDbConnection().CreateCommand();

        command.CommandText =
            """
            SELECT
                requested.user_id,
                COALESCE(revision.version, 0),
                COALESCE(
                    string_agg(
                        guild.guild_id::text,
                        ','
                        ORDER BY guild.guild_id
                    ) FILTER (
                        WHERE guild.is_premium
                            AND (
                                guild.premium_until_utc IS NULL
                                OR guild.premium_until_utc > now()
                            )
                    ),
                    ''
                ),
                COALESCE(revision.membership_version, 0)
            FROM unnest(@user_ids::numeric[]) AS requested(user_id)
            LEFT JOIN public.guild_list_revisions revision
                ON revision.user_id = requested.user_id
            LEFT JOIN public.user_guilds membership
                ON membership.discord_user_id = requested.user_id
            LEFT JOIN public.guild_data guild
                ON guild.guild_id = membership.guild_id
            GROUP BY requested.user_id, revision.version, revision.membership_version
            """;

        command.Parameters.Add(new NpgsqlParameter("user_ids", userIds.Select(id => (decimal)id).ToArray()));

        var result = new Dictionary<ulong, (long Version, string PremiumGuilds, long MembershipVersion)>();

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            result[(ulong)reader.GetDecimal(0)] = (reader.GetInt64(1), reader.GetString(2), reader.GetInt64(3));
        }

        return result;
    }
}
