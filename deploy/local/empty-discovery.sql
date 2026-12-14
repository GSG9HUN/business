-- Only for a newly initialized, empty Discovery cluster. Import uses cutover.sql.
DO $$
BEGIN
    IF current_database() <> 'discovery_db'
        OR (SELECT array_agg(version ORDER BY version) FROM discovery_schema_migrations) IS DISTINCT FROM ARRAY[1,2,3]
        OR EXISTS (TABLE favorite_track) OR EXISTS (TABLE user_music_settings)
        OR EXISTS (TABLE discovery_cutover) THEN
        RAISE EXCEPTION 'Fresh activation requires an empty Discovery v3 database';
    END IF;
END $$;
INSERT INTO discovery_cutover(transfer_id, source_database, active)
    VALUES (gen_random_uuid(), 'local-empty', true);
GRANT SELECT, INSERT, UPDATE (search_picker_enabled) ON user_music_settings TO discovery_runtime;
GRANT SELECT, DELETE, INSERT (user_id, track_key, track_identifier, title, author), UPDATE (track_key)
    ON favorite_track TO discovery_runtime;
