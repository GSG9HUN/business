\set ON_ERROR_STOP on
BEGIN ISOLATION LEVEL REPEATABLE READ READ ONLY;
DO $$
BEGIN
    IF current_database() = 'playlist_db' THEN
        RAISE EXCEPTION 'Export requires the frozen legacy source';
    END IF;
    IF EXISTS (SELECT FROM bot_control_commands WHERE type IN ('addSong','savePlaylist','loadPlaylist') AND status IN (0,1)) THEN
        RAISE EXCEPTION 'Drain pending and started playlist commands before export';
    END IF;
    IF pg_get_serial_sequence('playlists','id')::regclass IS DISTINCT FROM 'playlists_id_seq'::regclass
        OR pg_get_serial_sequence('playlist_tracks','id')::regclass IS DISTINCT FROM 'playlist_tracks_id_seq'::regclass THEN
        RAISE EXCEPTION 'Unexpected legacy sequence mapping';
    END IF;
    IF EXISTS (SELECT FROM playlists p LEFT JOIN guild_data g USING (guild_id) WHERE g.guild_id IS NULL) THEN
        RAISE EXCEPTION 'Resolve orphaned playlists before export';
    END IF;
END $$;

\copy (SELECT id,guild_id,name,artwork_uri FROM playlists ORDER BY id) TO 'playlists.csv' WITH (FORMAT csv, HEADER, ENCODING 'UTF8')
\copy (SELECT id,playlist_id,order_number,source,track_identifier,track_uri FROM playlist_tracks ORDER BY id) TO 'tracks.csv' WITH (FORMAT csv, HEADER, ENCODING 'UTF8')
\copy (SELECT guild_id,user_id,request_id,fingerprint,playlist_id FROM playlist_snapshot_receipts ORDER BY guild_id,user_id,request_id) TO 'snapshots.csv' WITH (FORMAT csv, HEADER, ENCODING 'UTF8')
\copy (SELECT command_id,guild_id,type AS command_type,playlist_saved_count AS saved_count FROM bot_control_commands WHERE playlist_saved_count IS NOT NULL ORDER BY command_id) TO 'commands.csv' WITH (FORMAT csv, HEADER, ENCODING 'UTF8')
\copy (SELECT (SELECT count(*) FROM playlists),(SELECT count(*) FROM playlist_tracks),(SELECT count(*) FROM playlist_snapshot_receipts),(SELECT count(*) FROM bot_control_commands WHERE playlist_saved_count IS NOT NULL),(SELECT last_value + is_called::int - 1 FROM playlists_id_seq),(SELECT last_value + is_called::int - 1 FROM playlist_tracks_id_seq)) TO 'manifest.csv' WITH (FORMAT csv, HEADER)
COMMIT;
