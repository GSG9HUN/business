using MelodiasMario.Identity.Persistence.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MelodiasMario.Identity.Api;

internal sealed class IdentityDatabaseHealthCheck : IHealthCheck
{
    private readonly IDbContextFactory<IdentityDbContext> _identityDbContextFactory;

    public IdentityDatabaseHealthCheck(IDbContextFactory<IdentityDbContext> identityDbContextFactory)
    {
        _identityDbContextFactory = identityDbContextFactory;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        await using var identityDbContext = await _identityDbContextFactory.CreateDbContextAsync(cancellationToken);
        await identityDbContext.Database.OpenConnectionAsync(cancellationToken);
        await using var command = identityDbContext.Database.GetDbConnection().CreateCommand();
        command.CommandText = """
            SELECT current_user = 'identity_runtime'
                AND EXISTS (SELECT 1 FROM identity_schema_migrations WHERE version = 1)
                AND bool_and(has_table_privilege(current_user, table_name, 'SELECT')
                    AND has_table_privilege(current_user, table_name, 'INSERT')
                    AND has_table_privilege(current_user, table_name, 'UPDATE'))
            FROM unnest(ARRAY['guild_data', 'guild_premium_audit', 'mobile_app_users', 'user_guilds',
                'mobile_app_sessions', 'mobile_app_user_settings', 'guild_language_preferences']) AS tables(table_name)
            """;

        return await command.ExecuteScalarAsync(cancellationToken) is true
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Identity runtime role or schema is unavailable.");
    }
}
