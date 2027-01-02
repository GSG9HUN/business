using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Discovery.Persistence.Database;

/// <summary>Checks Discovery schema versions and effective runtime permissions.</summary>
public sealed class DiscoveryStoreStatus(IDbContextFactory<DiscoveryDbContext> contextFactory)
{
    private const int TimeoutSeconds = 2;

    private const string DatabaseName = "discovery_db";
    private const string RoleName = "discovery_runtime";
    private const string Favorites = "public.favorite_track";
    private const string Settings = "public.user_music_settings";
    private const string TrackKey = "track_key";
    private static readonly int[] RequiredVersions = [1, 2, 3, 4, 5];
    private static readonly string[] InsertColumns = ["user_id", TrackKey, "track_identifier", "author", "title"];

    /// <summary>Verifies the effective role, column-specific grants and installed schema in one snapshot.</summary>
    public async Task<bool> IsReadyAsync(CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        db.Database.SetCommandTimeout(TimeoutSeconds);
        var roles = RuntimeRoles(db);
        var rolesWithSettingsAccess = WithSettingsAccess(roles);

        return await WithFavoriteAccess(rolesWithSettingsAccess, db).AnyAsync(cancellationToken);
    }

    /// <summary>Requires the expected database, restricted runtime role and installed schema.</summary>
    private static IQueryable<RuntimeRole> RuntimeRoles(DiscoveryDbContext db)
    {
        return db.CurrentRole().Where(role => Pg.CurrentDatabase() == DatabaseName
                && role.Name == RoleName
                && !role.Superuser
                && !role.CreateDatabase
                && !role.CreateRole
                && !role.Replication
                && !role.BypassRowSecurity
                && !db.Set<RoleMembership>().Any(membership => membership.Member == role.Id))
            .Where(role => !Pg.HasSchema("public", "CREATE")
                && !Pg.HasDatabase(Pg.CurrentDatabase(), "CREATE")
                && !Pg.HasTable("public.discovery_schema_migrations", "SELECT,INSERT,UPDATE,DELETE")
                && !Pg.HasTable("public.discovery_status", "INSERT,UPDATE,DELETE")
                && db.Set<DiscoveryStatus>().Any(status => status.InstalledVersions == RequiredVersions));
    }

    /// <summary>Only the picker flag may be updated on an existing preference.</summary>
    private static IQueryable<RuntimeRole> WithSettingsAccess(IQueryable<RuntimeRole> roles)
    {
        return roles.Where(role => Pg.HasTable(Settings, "SELECT")
            && Pg.HasTable(Settings, "INSERT")
            && Pg.HasColumn(Settings, "search_picker_enabled", "UPDATE")
            && !Pg.HasColumn(Settings, "user_id", "UPDATE")
            && !Pg.HasTable(Settings, "DELETE,TRUNCATE"));
    }

    /// <summary>Checks table and sequence privileges and verifies the exact writable column set.</summary>
    private static IQueryable<RuntimeRole> WithFavoriteAccess(IQueryable<RuntimeRole> roles, DiscoveryDbContext db)
    {
        var columns = db.Set<RelationColumn>()
            .Where(column => column.TableId == Pg.RelationId(Favorites) && column.Number > 0 && !column.Dropped);

        return roles.Where(role => Pg.HasTable(Favorites, "SELECT")
                && Pg.HasTable(Favorites, "DELETE")
                && !Pg.HasTable(Favorites, "TRUNCATE")
                && !Pg.HasSequence("public.favorite_track_id_seq", "UPDATE")
                && Pg.HasTable("public.favorite_revisions", "SELECT"))
            .Where(role => columns.All(column => Pg.HasColumn(Favorites, column.Name, "INSERT") == InsertColumns.Contains(column.Name)
                && Pg.HasColumn(Favorites, column.Name, "UPDATE") == (column.Name == TrackKey)));
    }
}
