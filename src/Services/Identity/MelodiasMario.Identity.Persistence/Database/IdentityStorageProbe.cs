using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence.Database;

/// <summary>Checks the runtime role, migration and table privileges without changing storage.</summary>
public sealed class IdentityStorageProbe(IDbContextFactory<IdentityDbContext> identityDbContextFactory)
{
    /// <summary>Returns true only if all required database capabilities are available.</summary>
    public async Task<bool> IsReadyAsync(CancellationToken cancellationToken)
    {
        await using var identityDbContext = await identityDbContextFactory.CreateDbContextAsync(cancellationToken);
        await identityDbContext.Database.OpenConnectionAsync(cancellationToken);
        await using var command = identityDbContext.Database.GetDbConnection()
            .CreateCommand();
        command.CommandText = """
            SELECT current_user = 'identity_runtime'
                AND EXISTS (SELECT 1 FROM identity_schema_migrations WHERE version = 3)
                AND has_table_privilege('public.guild_list_revisions','SELECT')
                AND bool_and(has_table_privilege(current_user, table_name, 'SELECT')
                    AND has_table_privilege(current_user, table_name, 'INSERT')
                    AND has_table_privilege(current_user, table_name, 'UPDATE'))
            FROM unnest(ARRAY['guild_data', 'guild_premium_audit', 'mobile_app_users', 'user_guilds',
                'mobile_app_sessions', 'mobile_app_user_settings', 'guild_language_preferences']) AS tables(table_name)
            """;

        return await command.ExecuteScalarAsync(cancellationToken) is true;
    }
}
