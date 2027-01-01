using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Persistence.Database;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MelodiasMario.Identity.Persistence.Guilds;

/// <summary>Reads revision and active premium projections in the same PostgreSQL statement.</summary>
public sealed class GuildRealtimeRevisionReader(IDbContextFactory<IdentityDbContext> identityDbContextFactory)
    : IGuildRealtimeRevisionReader
{
    private const int UserIdOrdinal = 0;
    private const int VersionOrdinal = 1;
    private const int PremiumGuildsOrdinal = 2;
    private const int MembershipVersionOrdinal = 3;
    private const string UserIdsParameter = "user_ids";

    /// <inheritdoc />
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

        command.Parameters.Add(new NpgsqlParameter(UserIdsParameter, userIds.Select(id => (decimal)id).ToArray()));

        var result = new Dictionary<ulong, (long Version, string PremiumGuilds, long MembershipVersion)>();

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            var userId = (ulong)reader.GetDecimal(UserIdOrdinal);
            result[userId] = (
                reader.GetInt64(VersionOrdinal),
                reader.GetString(PremiumGuildsOrdinal),
                reader.GetInt64(MembershipVersionOrdinal)
            );
        }

        return result;
    }
}
