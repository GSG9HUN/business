-- Offline only. Run from the owner export directory with the original forward export in baseline/.
-- Default to a full transaction rehearsal. Commit only with -v apply_to=<exact legacy database name>.
\set ON_ERROR_STOP on
\if :{?apply_to}
\else
\set apply_to ''
\endif
BEGIN;
SET LOCAL search_path = pg_catalog, public;
SET LOCAL lock_timeout = '5s';
SELECT :'apply_to' = current_database() AS apply, :'apply_to' IN ('',current_database()) AS valid_target \gset
\if :valid_target
\else
DO $$ BEGIN RAISE EXCEPTION 'Wrong rollback target'; END $$;
\endif

LOCK TABLE playlists, playlist_tracks, playlist_snapshot_receipts, bot_control_commands IN ACCESS EXCLUSIVE MODE;
LOCK TABLE guild_data IN SHARE MODE;
DO $$
BEGIN
    IF current_database() = 'playlist_db' OR to_regclass('public.playlist_schema_migrations') IS NOT NULL THEN
        RAISE EXCEPTION 'Expected the frozen legacy database';
    END IF;
    IF EXISTS (SELECT FROM bot_control_commands WHERE type IN ('addSong','savePlaylist','loadPlaylist') AND status IN (0,1)) THEN
        RAISE EXCEPTION 'Drain pending and started playlist commands before rollback';
    END IF;
    IF (SELECT count(*) FROM pg_attribute WHERE attrelid='playlists'::regclass AND attnum>0 AND NOT attisdropped) <> 4
        OR (SELECT count(*) FROM pg_attribute WHERE attrelid='playlist_tracks'::regclass AND attnum>0 AND NOT attisdropped) <> 6 THEN
        RAISE EXCEPTION 'Unexpected legacy columns require manual reconciliation';
    END IF;
    IF EXISTS (SELECT FROM pg_constraint WHERE contype = 'f' AND confrelid IN ('playlists'::regclass,'playlist_tracks'::regclass)
        AND NOT (conrelid = 'playlist_tracks'::regclass AND confrelid = 'playlists'::regclass)) THEN
        RAISE EXCEPTION 'Unexpected playlist dependents require manual reconciliation';
    END IF;
END $$;

-- Project by name because EF column order differs from the owner schema.
CREATE TEMP VIEW live_lists AS SELECT id,guild_id,name,artwork_uri FROM playlists;
CREATE TEMP VIEW live_tracks AS SELECT id,playlist_id,order_number,source,track_identifier,track_uri FROM playlist_tracks;
CREATE TEMP VIEW live_snapshots AS SELECT guild_id,user_id,request_id,fingerprint,playlist_id FROM playlist_snapshot_receipts;
CREATE TEMP VIEW live_commands AS SELECT command_id,guild_id,type AS command_type,playlist_saved_count AS saved_count
    FROM bot_control_commands WHERE playlist_saved_count IS NOT NULL;

CREATE TEMP TABLE old_lists AS TABLE live_lists WITH NO DATA;
CREATE TEMP TABLE old_tracks AS TABLE live_tracks WITH NO DATA;
CREATE TEMP TABLE old_snapshots AS TABLE live_snapshots WITH NO DATA;
CREATE TEMP TABLE old_commands AS TABLE live_commands WITH NO DATA;
CREATE TEMP TABLE new_lists (LIKE old_lists, PRIMARY KEY(id), UNIQUE(guild_id,name));
CREATE TEMP TABLE new_tracks (LIKE old_tracks, PRIMARY KEY(id), UNIQUE(playlist_id,order_number));
CREATE TEMP TABLE new_snapshots (LIKE old_snapshots, PRIMARY KEY(guild_id,user_id,request_id));
CREATE TEMP TABLE new_commands (LIKE old_commands, PRIMARY KEY(command_id));
CREATE TEMP TABLE closed_ids(guild_id numeric NOT NULL, command_id text PRIMARY KEY);
CREATE TEMP TABLE manifest(lists bigint,tracks bigint,snapshots bigint,commands bigint,closed bigint,next_list bigint,next_track bigint);
\copy old_lists FROM 'baseline/playlists.csv' WITH (FORMAT csv, HEADER MATCH, ENCODING 'UTF8')
\copy old_tracks FROM 'baseline/tracks.csv' WITH (FORMAT csv, HEADER MATCH, ENCODING 'UTF8')
\copy old_snapshots FROM 'baseline/snapshots.csv' WITH (FORMAT csv, HEADER MATCH, ENCODING 'UTF8')
\copy old_commands FROM 'baseline/commands.csv' WITH (FORMAT csv, HEADER MATCH, ENCODING 'UTF8')
\copy new_lists FROM 'playlists.csv' WITH (FORMAT csv, HEADER MATCH, ENCODING 'UTF8')
\copy new_tracks FROM 'tracks.csv' WITH (FORMAT csv, HEADER MATCH, ENCODING 'UTF8')
\copy new_snapshots FROM 'snapshots.csv' WITH (FORMAT csv, HEADER MATCH, ENCODING 'UTF8')
\copy new_commands FROM 'commands.csv' WITH (FORMAT csv, HEADER MATCH, ENCODING 'UTF8')
\copy closed_ids FROM 'closed.csv' WITH (FORMAT csv, HEADER MATCH, ENCODING 'UTF8')
\copy manifest FROM 'owner_manifest.csv' WITH (FORMAT csv, HEADER MATCH)

CREATE FUNCTION pg_temp.same_rows(a regclass,b regclass) RETURNS boolean LANGUAGE plpgsql AS $$
DECLARE equal_rows boolean;
BEGIN
    EXECUTE format('SELECT NOT EXISTS (TABLE %1$s EXCEPT ALL TABLE %2$s) AND NOT EXISTS (TABLE %2$s EXCEPT ALL TABLE %1$s)',a,b)
        INTO equal_rows;
    RETURN equal_rows;
END $$;

CREATE TEMP VIEW matches_owner AS SELECT
    pg_temp.same_rows('live_lists','new_lists') AND pg_temp.same_rows('live_tracks','new_tracks')
    AND pg_temp.same_rows('live_snapshots','new_snapshots') AND pg_temp.same_rows('live_commands','new_commands') AS exact;

DO $$
BEGIN
    IF (SELECT count(*) FROM manifest) <> 1 OR NOT EXISTS (SELECT FROM manifest
        WHERE lists = (SELECT count(*) FROM new_lists) AND tracks = (SELECT count(*) FROM new_tracks)
        AND snapshots = (SELECT count(*) FROM new_snapshots) AND commands = (SELECT count(*) FROM new_commands)
        AND closed = (SELECT count(*) FROM closed_ids) AND next_list > 0 AND next_track > 0) THEN
        RAISE EXCEPTION 'Incomplete owner export';
    END IF;
    IF NOT (SELECT exact FROM matches_owner) AND NOT (
        pg_temp.same_rows('live_lists','old_lists') AND pg_temp.same_rows('live_tracks','old_tracks')
        AND pg_temp.same_rows('live_snapshots','old_snapshots') AND pg_temp.same_rows('live_commands','old_commands')) THEN
        RAISE EXCEPTION 'Legacy drift since forward export. Reconcile independently';
    END IF;
    IF EXISTS (TABLE old_snapshots EXCEPT TABLE new_snapshots) OR EXISTS (TABLE old_commands EXCEPT TABLE new_commands)
        OR EXISTS (SELECT FROM old_lists JOIN new_lists USING(id) WHERE old_lists.guild_id <> new_lists.guild_id)
        OR EXISTS (SELECT FROM new_lists p LEFT JOIN guild_data g USING(guild_id) WHERE g.guild_id IS NULL OR p.id <= 0)
        OR EXISTS (SELECT FROM new_tracks t LEFT JOIN new_lists p ON p.id=t.playlist_id WHERE p.id IS NULL OR t.id <= 0)
        OR EXISTS (SELECT FROM new_tracks GROUP BY playlist_id HAVING min(order_number) <> 1 OR max(order_number) <> count(*))
        OR EXISTS (SELECT FROM new_snapshots s JOIN new_lists p ON p.id=s.playlist_id WHERE p.guild_id <> s.guild_id) THEN
        RAISE EXCEPTION 'Invalid ownership, order or missing historical receipt';
    END IF;
    -- Playback owns terminal status and payload. Never invent a command or silently turn a failure into success.
    IF EXISTS (SELECT FROM new_commands r WHERE r.saved_count IS NULL OR r.saved_count <= 0
        OR r.command_type NOT IN ('addSong','savePlaylist') OR NOT EXISTS
        (SELECT FROM bot_control_commands c WHERE c.command_id=r.command_id AND c.guild_id=r.guild_id
            AND c.type=r.command_type AND c.status=2 AND (c.playlist_saved_count IS NULL OR c.playlist_saved_count=r.saved_count)))
        OR EXISTS (SELECT FROM closed_ids f WHERE NOT EXISTS
        (SELECT FROM bot_control_commands c WHERE c.command_id=f.command_id AND c.guild_id=f.guild_id
            AND c.type IN ('addSong','savePlaylist') AND c.status=3 AND c.playlist_saved_count IS NULL)) THEN
        RAISE EXCEPTION 'Missing or inconsistent Playback command history';
    END IF;
END $$;

SELECT count(*) FILTER (WHERE n.id IS NULL) AS playlists_to_delete,
       count(*) FILTER (WHERE p.id IS NULL) AS playlists_to_add,
       count(*) FILTER (WHERE n.id IS NOT NULL AND p.id IS NOT NULL AND (p.guild_id,p.name,p.artwork_uri) IS DISTINCT FROM (n.guild_id,n.name,n.artwork_uri)) AS playlists_to_update
FROM live_lists p FULL JOIN new_lists n USING(id);

-- Replace only changed rows. Remove children first to support name swaps and reordered tracks.
CREATE TEMP TABLE changed_lists AS SELECT id FROM (TABLE live_lists EXCEPT TABLE new_lists) changed;
DELETE FROM playlist_tracks t WHERE t.playlist_id IN (TABLE changed_lists)
    OR NOT EXISTS (SELECT FROM new_tracks n WHERE n.id=t.id AND n.playlist_id=t.playlist_id
        AND n.order_number=t.order_number AND n.source=t.source AND n.track_identifier=t.track_identifier AND n.track_uri=t.track_uri);
DELETE FROM playlists WHERE id IN (TABLE changed_lists);
INSERT INTO playlists(id,guild_id,name,artwork_uri) SELECT * FROM new_lists n WHERE NOT EXISTS (SELECT FROM playlists p WHERE p.id=n.id);
INSERT INTO playlist_tracks(id,playlist_id,order_number,source,track_identifier,track_uri)
    SELECT * FROM new_tracks n WHERE NOT EXISTS (SELECT FROM playlist_tracks t WHERE t.id=n.id);
INSERT INTO playlist_snapshot_receipts(guild_id,user_id,request_id,fingerprint,playlist_id)
    SELECT * FROM new_snapshots EXCEPT TABLE live_snapshots;
UPDATE bot_control_commands c SET playlist_saved_count=r.saved_count FROM new_commands r
    WHERE c.command_id=r.command_id AND c.playlist_saved_count IS NULL;

DO $$
DECLARE
    list_seq regclass := pg_get_serial_sequence('playlists','id')::regclass;
    track_seq regclass := pg_get_serial_sequence('playlist_tracks','id')::regclass;
    watermark bigint;
BEGIN
    IF NOT (SELECT exact FROM matches_owner) OR list_seq IS NULL OR track_seq IS NULL THEN
        RAISE EXCEPTION 'Reverse parity or sequence verification failed';
    END IF;
    -- Transactional RESTART also rolls back on a dry run. Preserve unconsumed restart values.
    EXECUTE format('SELECT last_value + is_called::int FROM %s',list_seq) INTO watermark;
    SELECT greatest(watermark,next_list,(SELECT max(id)+1 FROM playlists),
        (SELECT max(playlist_id)+1 FROM playlist_snapshot_receipts)) INTO watermark FROM manifest;
    EXECUTE format('ALTER SEQUENCE %s RESTART WITH %s',list_seq,watermark);
    EXECUTE format('SELECT last_value + is_called::int FROM %s',track_seq) INTO watermark;
    SELECT greatest(watermark,next_track,(SELECT max(id)+1 FROM playlist_tracks)) INTO watermark FROM manifest;
    EXECUTE format('ALTER SEQUENCE %s RESTART WITH %s',track_seq,watermark);
END $$;
TABLE manifest;
\if :apply
COMMIT;
\echo 'Reverse reconciliation committed. Keep routes frozen until independent verification.'
\else
ROLLBACK;
\echo 'Dry run passed. No changes committed.'
\endif
