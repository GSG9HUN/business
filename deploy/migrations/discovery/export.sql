\set ON_ERROR_STOP on
BEGIN ISOLATION LEVEL REPEATABLE READ READ ONLY;
SET LOCAL TIME ZONE 'UTC';
\ir check-sequence.sql
\if :reverse
DO $$
BEGIN
    IF current_database() <> 'discovery_db' OR NOT EXISTS (SELECT FROM public.discovery_cutover WHERE NOT active)
       OR has_any_column_privilege('discovery_runtime', 'public.favorite_track', 'INSERT,UPDATE')
       OR has_table_privilege('discovery_runtime', 'public.favorite_track', 'DELETE')
       OR has_any_column_privilege('discovery_runtime', 'public.user_music_settings', 'INSERT,UPDATE')
       OR has_table_privilege('discovery_runtime', 'public.user_music_settings', 'DELETE') THEN
        RAISE EXCEPTION 'Freeze the Discovery writer before exporting';
    END IF;
END $$;
\else
DO $$
BEGIN
    IF current_database() = 'discovery_db' THEN
        RAISE EXCEPTION 'Expected a frozen legacy database';
    END IF;
END $$;
\endif
\copy (SELECT id,user_id,track_key,track_identifier,title,author,added_at_utc FROM public.favorite_track ORDER BY id) TO 'favorites.csv' WITH (FORMAT csv, ENCODING 'UTF8')
\copy (SELECT user_id,search_picker_enabled FROM public.user_music_settings ORDER BY user_id) TO 'picker.csv' WITH (FORMAT csv, ENCODING 'UTF8')
\if :reverse
\copy (SELECT transfer_id,source_database,true,(SELECT count(*) FROM public.favorite_track), (SELECT count(*) FROM public.user_music_settings), (SELECT CASE WHEN is_called THEN last_value ELSE last_value-1 END FROM public.favorite_track_id_seq) FROM public.discovery_cutover) TO 'manifest.csv' WITH (FORMAT csv, ENCODING 'UTF8')
\else
\copy (SELECT gen_random_uuid(),current_database(),false,(SELECT count(*) FROM public.favorite_track), (SELECT count(*) FROM public.user_music_settings), (SELECT CASE WHEN is_called THEN last_value ELSE last_value-1 END FROM public.favorite_track_id_seq)) TO 'manifest.csv' WITH (FORMAT csv, ENCODING 'UTF8')
\endif
COMMIT;
