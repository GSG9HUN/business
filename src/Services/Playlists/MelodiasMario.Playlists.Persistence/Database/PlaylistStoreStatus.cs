using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playlists.Persistence.Database;

/// <summary>Checks the active database role, migration history, triggers and runtime privileges without writing.</summary>
public sealed class PlaylistStoreStatus(PlaylistDbContext playlistDbContext)
{
    /// <summary>Returns whether the connection is safe to use for playlist writes.</summary>
    public async Task<bool> IsReadyAsync(CancellationToken cancellationToken)
    {
        await playlistDbContext.Database.OpenConnectionAsync(cancellationToken);

        try
        {
            await using var command = playlistDbContext.Database.GetDbConnection()
                .CreateCommand();
            command.CommandText = """
                SELECT current_database() = 'playlist_db' AND current_user = 'playlist_runtime'
                AND (SELECT array_agg(version ORDER BY version) FROM playlist_schema_migrations) = ARRAY[1,2,3,4,5]
                AND has_table_privilege(current_user, 'playlist_event_heads', 'SELECT')
                AND has_table_privilege(current_user, 'playlist_outbox', 'SELECT')
                AND NOT has_table_privilege(current_user, 'playlist_outbox', 'INSERT,UPDATE,DELETE,TRUNCATE')
                AND NOT has_table_privilege(current_user, 'playlist_event_heads', 'INSERT,UPDATE,DELETE,TRUNCATE')
                AND EXISTS (SELECT FROM pg_trigger WHERE tgrelid = 'playlists'::regclass
                    AND tgname = 'playlist_change' AND tgenabled IN ('O','A'))
                AND EXISTS (SELECT FROM pg_trigger WHERE tgrelid = 'playlist_tracks'::regclass
                    AND tgname = 'playlist_track_change' AND tgenabled IN ('O','A'))
                AND NOT has_schema_privilege(current_user, 'public', 'CREATE')
                AND NOT has_table_privilege(current_user, 'playlist_schema_migrations', 'INSERT,UPDATE,DELETE,TRUNCATE')
                AND has_sequence_privilege(current_user, 'playlists_id_seq', 'USAGE')
                AND has_sequence_privilege(current_user, 'playlist_tracks_id_seq', 'USAGE')
                AND bool_and(has_table_privilege(current_user, name, 'SELECT')
                AND has_table_privilege(current_user, name, 'INSERT')
                AND NOT has_table_privilege(current_user, name, 'TRUNCATE')
                AND CASE WHEN name IN ('playlists','playlist_tracks')
                    THEN has_table_privilege(current_user, name, 'UPDATE')
                    AND has_table_privilege(current_user, name, 'DELETE')
                        ELSE NOT has_table_privilege(current_user, name, 'UPDATE,DELETE') END)
                FROM unnest(ARRAY['playlists','playlist_tracks','playlist_snapshot_receipts',
                    'playlist_command_receipts','playlist_closed_commands']) AS required(name)
                """;

            return await command.ExecuteScalarAsync(cancellationToken) is true;
        }
        finally
        {
            await playlistDbContext.Database.CloseConnectionAsync();
        }
    }
}
