using MelodiasMario.Identity.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence;

/// <summary>Returns only active, short-lived guild grants for Playback.</summary>
public sealed class PlaybackEntitlementReader
{
    private readonly IDbContextFactory<IdentityDbContext> _identityDbContextFactory;

    public PlaybackEntitlementReader(IDbContextFactory<IdentityDbContext> identityDbContextFactory)
    {
        _identityDbContextFactory = identityDbContextFactory;
    }

    public async Task<string> ReadPremiumAsync(CancellationToken cancellationToken)
    {
        await using var db = await _identityDbContextFactory.CreateDbContextAsync(cancellationToken);
        await db.Database.OpenConnectionAsync(cancellationToken);
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = """
            SELECT jsonb_build_object('captured', statement_timestamp(), 'grants',
                ARRAY(SELECT jsonb_build_object('guild', guild_id, 'expires',
                    LEAST(premium_until_utc, statement_timestamp() + interval '60 seconds'))
                    FROM guild_data WHERE is_premium AND (premium_until_utc IS NULL OR premium_until_utc > statement_timestamp())))::text
            """;
        return (string)(await command.ExecuteScalarAsync(cancellationToken)
            ?? throw new InvalidOperationException("Missing Playback premium grants."));
    }
}
