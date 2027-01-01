using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence;

/// <summary>Captures active guild entitlements against the PostgreSQL statement clock.</summary>
public sealed class PlaybackEntitlementReader(IDbContextFactory<IdentityDbContext> identityDbContextFactory)
    : IPlaybackEntitlementReader
{
    private const int CapturedOrdinal = 0;
    private const int GuildIdOrdinal = 1;
    private const int PremiumUntilOrdinal = 2;

    /// <inheritdoc />
    public async Task<(DateTimeOffset Captured, IReadOnlyList<(ulong GuildId, DateTimeOffset? Until)> Grants)> ReadPremiumAsync(
        CancellationToken cancellationToken
    )
    {
        await using var dbContext = await identityDbContextFactory.CreateDbContextAsync(cancellationToken);
        await dbContext.Database.OpenConnectionAsync(cancellationToken);
        await using var command = dbContext.Database.GetDbConnection()
            .CreateCommand();
        command.CommandText = """
            SELECT observation.captured, guild.guild_id, guild.premium_until_utc
            FROM (SELECT statement_timestamp() AS captured) AS observation
            LEFT JOIN guild_data AS guild ON guild.is_premium
                AND (guild.premium_until_utc IS NULL OR guild.premium_until_utc > observation.captured)
            """;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new InvalidOperationException("Missing Playback premium grants.");
        }

        var captured = reader.GetFieldValue<DateTimeOffset>(CapturedOrdinal);
        var grants = new List<(ulong GuildId, DateTimeOffset? Until)>();

        do
        {
            if (!reader.IsDBNull(GuildIdOrdinal))
            {
                var guildId = (ulong)reader.GetDecimal(GuildIdOrdinal);
                DateTimeOffset? until = reader.IsDBNull(PremiumUntilOrdinal) ? null : reader.GetFieldValue<DateTimeOffset>(PremiumUntilOrdinal);
                grants.Add((guildId, until));
            }
        } while (await reader.ReadAsync(cancellationToken));

        return (captured, grants);
    }
}
