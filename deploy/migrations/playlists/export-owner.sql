-- Run in an empty private directory after stopping all owner instances and fencing their login.
\set ON_ERROR_STOP on
BEGIN ISOLATION LEVEL REPEATABLE READ READ ONLY;
SET LOCAL search_path = pg_catalog, public;
DO $$
BEGIN
    IF current_database() <> 'playlist_db'
        OR (SELECT array_agg(version ORDER BY version) FROM playlist_schema_migrations) IS DISTINCT FROM ARRAY[1,2] THEN
        RAISE EXCEPTION 'Expected playlist_db version 2';
    END IF;
    IF EXISTS (SELECT FROM pg_roles WHERE rolname = 'playlist_runtime' AND rolcanlogin)
        OR EXISTS (SELECT FROM pg_stat_activity WHERE datname = current_database() AND usename = 'playlist_runtime') THEN
        RAISE EXCEPTION 'Fence playlist_runtime with NOLOGIN and drain existing sessions first';
    END IF;
END $$;
\copy (SELECT id,guild_id,name,artwork_uri FROM playlists ORDER BY id) TO 'playlists.csv' WITH (FORMAT csv, HEADER, ENCODING 'UTF8')
\copy (SELECT id,playlist_id,order_number,source,track_identifier,track_uri FROM playlist_tracks ORDER BY id) TO 'tracks.csv' WITH (FORMAT csv, HEADER, ENCODING 'UTF8')
\copy (SELECT guild_id,user_id,request_id,fingerprint,playlist_id FROM playlist_snapshot_receipts ORDER BY guild_id,user_id,request_id) TO 'snapshots.csv' WITH (FORMAT csv, HEADER, ENCODING 'UTF8')
\copy (SELECT command_id,guild_id,command_type,saved_count FROM playlist_command_receipts ORDER BY command_id) TO 'commands.csv' WITH (FORMAT csv, HEADER, ENCODING 'UTF8')
\copy (SELECT guild_id,command_id FROM playlist_closed_commands ORDER BY guild_id,command_id) TO 'closed.csv' WITH (FORMAT csv, HEADER, ENCODING 'UTF8')
\copy (SELECT (SELECT count(*) FROM playlists) AS lists,(SELECT count(*) FROM playlist_tracks) AS tracks,(SELECT count(*) FROM playlist_snapshot_receipts) AS snapshots,(SELECT count(*) FROM playlist_command_receipts) AS commands,(SELECT count(*) FROM playlist_closed_commands) AS closed,(SELECT last_value + is_called::int FROM playlists_id_seq) AS next_list,(SELECT last_value + is_called::int FROM playlist_tracks_id_seq) AS next_track) TO 'owner_manifest.csv' WITH (FORMAT csv, HEADER)
COMMIT;
