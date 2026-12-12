\set ON_ERROR_STOP on
BEGIN;
SET LOCAL lock_timeout = '10s';
\ir load.sql
CREATE TEMP TABLE original_favorites (LIKE incoming_favorites INCLUDING ALL) ON COMMIT DROP;
CREATE TEMP TABLE original_picker (LIKE incoming_picker INCLUDING ALL) ON COMMIT DROP;
CREATE TEMP TABLE original_manifest (LIKE incoming_manifest INCLUDING ALL) ON COMMIT DROP;
\copy original_favorites FROM 'original/favorites.csv' WITH (FORMAT csv, ENCODING 'UTF8')
\copy original_picker FROM 'original/picker.csv' WITH (FORMAT csv, ENCODING 'UTF8')
\copy original_manifest FROM 'original/manifest.csv' WITH (FORMAT csv, ENCODING 'UTF8')

DO $$
BEGIN
    IF current_database() = 'discovery_db' OR (SELECT count(*) FROM original_manifest) <> 1
       OR NOT EXISTS (
           SELECT FROM original_manifest o JOIN incoming_manifest i USING (transfer_id,source_database)
           WHERE o.source_database = current_database() AND NOT o.reverse AND i.reverse
             AND i.high_id >= o.high_id AND o.favorites = (SELECT count(*) FROM original_favorites)
             AND o.picker = (SELECT count(*) FROM original_picker)
       ) THEN
        RAISE EXCEPTION 'Wrong rollback database or unrelated exports';
    END IF;

    IF (SELECT same FROM matches_incoming) AND (SELECT high_id FROM watermark) = (SELECT high_id FROM incoming_manifest) THEN
        RETURN;
    END IF;

    IF (SELECT high_id FROM watermark) <> (SELECT high_id FROM original_manifest)
       OR EXISTS ((TABLE live_favorites EXCEPT TABLE original_favorites) UNION ALL
                  (TABLE original_favorites EXCEPT TABLE live_favorites))
       OR EXISTS ((TABLE live_picker EXCEPT TABLE original_picker) UNION ALL
                  (TABLE original_picker EXCEPT TABLE live_picker)) THEN
        RAISE EXCEPTION 'Legacy drift detected. Resolve before retrying';
    END IF;

    IF EXISTS (SELECT FROM original_favorites o JOIN incoming_favorites i USING (id) WHERE o IS DISTINCT FROM i)
       OR EXISTS (SELECT FROM incoming_favorites i LEFT JOIN original_favorites o USING (id)
                  WHERE o.id IS NULL AND i.id <= (SELECT high_id FROM original_manifest))
       OR EXISTS (SELECT FROM original_picker o LEFT JOIN incoming_picker i USING (user_id) WHERE i.user_id IS NULL) THEN
        RAISE EXCEPTION 'Unexpected change to immutable favorites, reused IDs or missing preferences';
    END IF;

    DELETE FROM public.favorite_track f WHERE NOT EXISTS (SELECT FROM incoming_favorites i WHERE i.id = f.id);
    INSERT INTO public.favorite_track(id,user_id,track_key,track_identifier,title,author,added_at_utc)
        SELECT i.* FROM incoming_favorites i WHERE NOT EXISTS (SELECT FROM public.favorite_track f WHERE f.id = i.id);
    INSERT INTO public.user_music_settings(user_id,search_picker_enabled) TABLE incoming_picker
        ON CONFLICT (user_id) DO UPDATE SET search_picker_enabled = EXCLUDED.search_picker_enabled;
END $$;
\ir parity.sql
\if :apply
COMMIT;
\else
ROLLBACK;
\endif
