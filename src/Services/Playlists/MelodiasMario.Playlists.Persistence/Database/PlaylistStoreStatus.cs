using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playlists.Persistence.Database;

/// <summary>Checks the active database role, migration history, triggers and runtime privileges without writing.</summary>
public sealed class PlaylistStoreStatus(PlaylistDbContext playlistDbContext)
{
    private const string RoleName = "playlist_runtime";
    private const string DatabaseName = "playlist_db";
    private const int FirstVersion = 1;
    private const int LatestVersion = 5;
    private const char OriginMode = 'O';
    private const char AlwaysMode = 'A';
    private const string Playlists = "playlists";
    private const string Tracks = "playlist_tracks";
    private const string EventHeads = "playlist_event_heads";
    private const string Outbox = "playlist_outbox";
    private const string WritePrivileges = "INSERT,UPDATE,DELETE,TRUNCATE";
    private static readonly string[] Tables =
    [
        Playlists,
        Tracks,
        "playlist_snapshot_receipts",
        "playlist_command_receipts",
        "playlist_closed_commands"
    ];

    /// <summary>Requires every migration, both realtime triggers and precisely the expected runtime grants.</summary>
    public async Task<bool> IsReadyAsync(CancellationToken cancellationToken)
    {
        var triggers = playlistDbContext.Set<DatabaseTrigger>()
            .Where(trigger => trigger.Mode == OriginMode || trigger.Mode == AlwaysMode);
        var roles = playlistDbContext.CurrentRole().Where(role => role.Name == RoleName
            && Pg.CurrentDatabase() == DatabaseName
            && playlistDbContext.Set<SchemaMigration>()
                .GroupBy(migration => true)
                .Any(history => history.Count() == LatestVersion
                    && history.Min(migration => migration.Version) == FirstVersion
                    && history.Max(migration => migration.Version) == LatestVersion)
            && Pg.HasTable(EventHeads, "SELECT")
            && Pg.HasTable(Outbox, "SELECT")
            && !Pg.HasTable(EventHeads, WritePrivileges)
            && !Pg.HasTable(Outbox, WritePrivileges)
            && triggers.Any(trigger => trigger.TableId == Pg.RelationId(Playlists) && trigger.Name == "playlist_change")
            && triggers.Any(trigger => trigger.TableId == Pg.RelationId(Tracks) && trigger.Name == "playlist_track_change")
            && !Pg.HasSchema("public", "CREATE")
            && !Pg.HasTable("playlist_schema_migrations", WritePrivileges)
            && Pg.HasSequence("playlists_id_seq", "USAGE")
            && Pg.HasSequence("playlist_tracks_id_seq", "USAGE"));

        foreach (var table in Tables)
        {
            var mutable = table is Playlists or Tracks;
            roles = roles.Where(role => Pg.HasTable(table, "SELECT")
                && Pg.HasTable(table, "INSERT")
                && !Pg.HasTable(table, "TRUNCATE")
                && (mutable
                    ? Pg.HasTable(table, "UPDATE") && Pg.HasTable(table, "DELETE")
                    : !Pg.HasTable(table, "UPDATE,DELETE")));
        }

        return await roles.AnyAsync(cancellationToken);
    }
}
