using Npgsql;

namespace MelodiasMario.Discovery.Persistence.Database;

/// <summary>Check the active transfer and effective permissions using only the runtime connection.</summary>
public sealed class DiscoveryStoreStatus(NpgsqlDataSource dataSource)
{
    public async Task<bool> IsReadyAsync(CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("""
            SELECT current_database() = 'discovery_db' AND current_user = 'discovery_runtime'
                AND NOT EXISTS (SELECT FROM pg_roles WHERE rolname = current_user AND
                    (rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls))
                AND NOT EXISTS (SELECT FROM pg_auth_members WHERE member = current_user::regrole)
                AND NOT has_schema_privilege('public', 'CREATE')
                AND NOT has_database_privilege(current_database(), 'CREATE')
                AND NOT has_table_privilege('public.discovery_schema_migrations', 'SELECT,INSERT,UPDATE,DELETE')
                AND NOT has_table_privilege('public.discovery_cutover', 'SELECT,INSERT,UPDATE,DELETE')
                AND NOT has_table_privilege('public.discovery_status', 'INSERT,UPDATE,DELETE')
                AND has_table_privilege('public.user_music_settings', 'SELECT')
                AND has_table_privilege('public.user_music_settings', 'INSERT')
                AND has_column_privilege('public.user_music_settings', 'search_picker_enabled', 'UPDATE')
                AND NOT has_column_privilege('public.user_music_settings', 'user_id', 'UPDATE')
                AND NOT has_table_privilege('public.user_music_settings', 'DELETE,TRUNCATE')
                AND has_table_privilege('public.favorite_track', 'SELECT')
                AND has_table_privilege('public.favorite_track', 'DELETE')
                AND NOT has_table_privilege('public.favorite_track', 'TRUNCATE')
                AND NOT has_sequence_privilege('public.favorite_track_id_seq', 'UPDATE')
                AND NOT EXISTS (
                    SELECT FROM pg_attribute
                    WHERE attrelid = 'public.favorite_track'::regclass AND attnum > 0 AND NOT attisdropped
                      AND (has_column_privilege('public.favorite_track', attname, 'INSERT') <>
                            (attname IN ('user_id','track_key','track_identifier','author','title'))
                        OR has_column_privilege('public.favorite_track', attname, 'UPDATE') <> (attname = 'track_key'))
                )
                AND EXISTS (SELECT FROM public.discovery_status WHERE active AND versions = ARRAY[1,2,3])
            """);
        command.CommandTimeout = 2;
        return await command.ExecuteScalarAsync(cancellationToken) is true;
    }
}
