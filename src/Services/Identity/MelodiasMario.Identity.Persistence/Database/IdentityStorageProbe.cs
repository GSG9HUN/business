using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence.Database;

/// <summary>Checks the runtime role, migration and table privileges without changing storage.</summary>
public sealed class IdentityStorageProbe(IDbContextFactory<IdentityDbContext> identityDbContextFactory)
{
    private const int RequiredVersion = 3;
    private const string RuntimeRoleName = "identity_runtime";
    private static readonly string[] WritableTables =
    [
        "guild_data",
        "guild_premium_audit",
        "mobile_app_users",
        "user_guilds",
        "mobile_app_sessions",
        "mobile_app_user_settings",
        "guild_language_preferences"
    ];

    /// <summary>Checks Identity privileges without changing storage or opening one query per table.</summary>
    public async Task<bool> IsReadyAsync(CancellationToken cancellationToken)
    {
        await using var db = await identityDbContextFactory.CreateDbContextAsync(cancellationToken);
        var roles = db.CurrentRole().Where(role => role.Name == RuntimeRoleName
            && db.Set<SchemaMigration>().Any(migration => migration.Version == RequiredVersion)
            && Pg.HasTable("public.guild_list_revisions", "SELECT"));

        foreach (var table in WritableTables)
        {
            roles = roles.Where(role => Pg.HasTable(table, "SELECT") && Pg.HasTable(table, "INSERT") && Pg.HasTable(table, "UPDATE"));
        }

        return await roles.AnyAsync(cancellationToken);
    }
}
