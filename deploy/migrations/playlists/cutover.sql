-- Offline import only. Refuse divergent rows and deletions instead of overwriting owner data.
\set ON_ERROR_STOP on
BEGIN;
SET LOCAL lock_timeout = '5s';
DO $$
BEGIN
    IF current_database() <> 'playlist_db' OR (SELECT max(version) FROM playlist_schema_migrations) IS DISTINCT FROM 2 THEN
        RAISE EXCEPTION 'Expected playlist_db schema version 2';
    END IF;
END $$;

LOCK TABLE playlists, playlist_tracks, playlist_snapshot_receipts, playlist_command_receipts, playlist_closed_commands IN ACCESS EXCLUSIVE MODE;
DO $$
BEGIN
    IF EXISTS (SELECT FROM playlist_closed_commands) THEN
        RAISE EXCEPTION 'Target has already settled remote commands. Reconcile before importing.';
    END IF;
END $$;
CREATE TEMP TABLE incoming_playlists (LIKE playlists INCLUDING INDEXES) ON COMMIT DROP;
CREATE TEMP TABLE incoming_tracks (LIKE playlist_tracks INCLUDING INDEXES) ON COMMIT DROP;
CREATE TEMP TABLE incoming_snapshots (LIKE playlist_snapshot_receipts INCLUDING INDEXES) ON COMMIT DROP;
CREATE TEMP TABLE incoming_commands (LIKE playlist_command_receipts INCLUDING INDEXES) ON COMMIT DROP;
CREATE TEMP TABLE manifest (lists bigint, tracks bigint, snapshots bigint, commands bigint, list_high bigint, track_high bigint) ON COMMIT DROP;
\copy incoming_playlists FROM 'playlists.csv' WITH (FORMAT csv, HEADER MATCH, ENCODING 'UTF8')
\copy incoming_tracks FROM 'tracks.csv' WITH (FORMAT csv, HEADER MATCH, ENCODING 'UTF8')
\copy incoming_snapshots FROM 'snapshots.csv' WITH (FORMAT csv, HEADER MATCH, ENCODING 'UTF8')
\copy incoming_commands FROM 'commands.csv' WITH (FORMAT csv, HEADER MATCH, ENCODING 'UTF8')
\copy manifest FROM 'manifest.csv' WITH (FORMAT csv, HEADER)

DO $$
BEGIN
    IF (SELECT count(*) FROM manifest) <> 1 OR NOT EXISTS (
        SELECT FROM manifest WHERE lists = (SELECT count(*) FROM incoming_playlists)
        AND tracks = (SELECT count(*) FROM incoming_tracks)
        AND snapshots = (SELECT count(*) FROM incoming_snapshots)
        AND commands = (SELECT count(*) FROM incoming_commands)
        AND list_high >= 0 AND track_high >= 0
    ) THEN
        RAISE EXCEPTION 'Incomplete snapshot';
    END IF;
    IF EXISTS (SELECT FROM incoming_tracks GROUP BY playlist_id HAVING min(order_number) <> 1 OR max(order_number) <> count(*))
        OR EXISTS (SELECT FROM incoming_snapshots s JOIN incoming_playlists p ON p.id = s.playlist_id WHERE p.guild_id <> s.guild_id)
        OR EXISTS (SELECT FROM incoming_playlists WHERE id <= 0)
        OR EXISTS (SELECT FROM incoming_tracks WHERE id <= 0) THEN
        RAISE EXCEPTION 'Invalid IDs, ownership or track order';
    END IF;
END $$;

INSERT INTO playlists SELECT * FROM incoming_playlists ON CONFLICT DO NOTHING;
INSERT INTO playlist_tracks SELECT * FROM incoming_tracks ON CONFLICT DO NOTHING;
INSERT INTO playlist_snapshot_receipts SELECT * FROM incoming_snapshots ON CONFLICT DO NOTHING;
INSERT INTO playlist_command_receipts SELECT * FROM incoming_commands ON CONFLICT DO NOTHING;

DO $$
DECLARE
    next_list bigint;
    next_track bigint;
BEGIN
    IF EXISTS (TABLE playlists EXCEPT TABLE incoming_playlists)
        OR EXISTS (TABLE incoming_playlists EXCEPT TABLE playlists)
        OR EXISTS (TABLE playlist_tracks EXCEPT TABLE incoming_tracks)
        OR EXISTS (TABLE incoming_tracks EXCEPT TABLE playlist_tracks)
        OR EXISTS (TABLE playlist_snapshot_receipts EXCEPT TABLE incoming_snapshots)
        OR EXISTS (TABLE incoming_snapshots EXCEPT TABLE playlist_snapshot_receipts)
        OR EXISTS (TABLE playlist_command_receipts EXCEPT TABLE incoming_commands)
        OR EXISTS (TABLE incoming_commands EXCEPT TABLE playlist_command_receipts) THEN
        RAISE EXCEPTION 'Source and target differ. Reconcile offline or use a fresh staging database';
    END IF;

    -- Preserve deleted IDs and never rewind a target sequence, including an unused restart value.
    SELECT greatest(list_high + 1, (SELECT max(id) + 1 FROM playlists),
        (SELECT max(playlist_id) + 1 FROM playlist_snapshot_receipts),
        (SELECT last_value + is_called::int FROM playlists_id_seq)) INTO next_list FROM manifest;
    SELECT greatest(track_high + 1, (SELECT max(id) + 1 FROM playlist_tracks),
        (SELECT last_value + is_called::int FROM playlist_tracks_id_seq)) INTO next_track FROM manifest;
    EXECUTE format('ALTER SEQUENCE playlists_id_seq RESTART WITH %s', next_list);
    EXECUTE format('ALTER SEQUENCE playlist_tracks_id_seq RESTART WITH %s', next_track);
END $$;
COMMIT;
