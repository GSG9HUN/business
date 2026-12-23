\set ON_ERROR_STOP on
-- Run on a disposable migrated playlist_db as migration owner.
-- This fixture only writes inside a transaction. The dedicated guild must be unused.
BEGIN;
SET LOCAL ROLE playlist_runtime;
DO $$
DECLARE
    g CONSTANT numeric := 18446744073709551614;
    p bigint;
    observed bigint;
BEGIN
    IF EXISTS (SELECT FROM playlists WHERE guild_id = g) OR
       EXISTS (SELECT FROM playlist_event_heads WHERE guild_id = g) THEN
        RAISE EXCEPTION 'Choose an unused test guild';
    END IF;
    INSERT INTO playlists(guild_id, name) VALUES (g, 'Realtime fixture') RETURNING id INTO p;
    INSERT INTO playlist_tracks(playlist_id,order_number,source,track_identifier,track_uri)
        SELECT p, i, 'test', i::text, 'test:' || i FROM generate_series(1,10) AS s(i);
    IF (SELECT count(*) FROM playlist_outbox WHERE guild_id = g) <> 1
        OR NOT EXISTS (SELECT FROM playlist_outbox WHERE guild_id = g AND playlist_id = p
            AND version = 1 AND event_name = 'PlaylistCreated') THEN
        RAISE EXCEPTION 'Snapshot wrote more than one invalidation or emitted the wrong shape';
    END IF;
    BEGIN
        INSERT INTO playlists(guild_id, name) VALUES (g, 'Will roll back');
        RAISE EXCEPTION 'rollback fixture' USING ERRCODE = 'P1234';
    EXCEPTION WHEN SQLSTATE 'P1234' THEN NULL;
    END;
    SELECT version INTO observed FROM playlist_event_heads WHERE guild_id = g;
    IF observed IS DISTINCT FROM 1 THEN RAISE EXCEPTION 'Rollback advanced the cursor'; END IF;
    DELETE FROM playlists WHERE id = p;
    IF (SELECT count(*) FROM playlist_outbox WHERE guild_id = g) <> 1 OR NOT EXISTS (
        SELECT FROM playlist_outbox WHERE guild_id = g AND event_name = 'PlaylistDeleted'
    ) THEN RAISE EXCEPTION 'Cascade did not produce one delete'; END IF;
    IF has_table_privilege(current_user, 'playlist_outbox', 'INSERT,UPDATE,DELETE') THEN
        RAISE EXCEPTION 'Runtime must be read only on the outbox';
    END IF;
END $$;
ROLLBACK;