using MelodiasMario.Identity.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence;

/// <summary>Reads a consistent compatibility snapshot without credentials, sessions or Playback settings.</summary>
public sealed class LegacyProjectionReader
{
    private readonly IDbContextFactory<IdentityDbContext> _identityDbContextFactory;

    public LegacyProjectionReader(IDbContextFactory<IdentityDbContext> identityDbContextFactory)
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

    public async Task<string> ReadAsync(CancellationToken cancellationToken)
    {
        await using var identityDbContext = await _identityDbContextFactory.CreateDbContextAsync(cancellationToken);
        await identityDbContext.Database.OpenConnectionAsync(cancellationToken);
        await using var command = identityDbContext.Database.GetDbConnection().CreateCommand();
        command.CommandText = """
            SELECT jsonb_build_object(
                'version', 1,
                'captured', statement_timestamp(),
                'guilds', ARRAY(SELECT to_jsonb(g) FROM
                    (SELECT guild_id, is_premium, premium_until_utc FROM guild_data) g),
                'users', ARRAY(SELECT to_jsonb(u) FROM
                    (SELECT discord_user_id, username, global_name, avatar_hash, created_at_utc, last_login_at_utc
                     FROM mobile_app_users) u),
                'memberships', ARRAY(SELECT to_jsonb(m) FROM
                    (SELECT discord_user_id, guild_id, name, icon_hash, permissions, is_owner, last_seen_at_utc
                     FROM user_guilds) m)
            )::text
            """;

        return (string)(await command.ExecuteScalarAsync(cancellationToken)
            ?? throw new InvalidOperationException("Missing projection snapshot."));
    }
}
