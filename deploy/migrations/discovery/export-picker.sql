\set ON_ERROR_STOP on
BEGIN READ ONLY;
\copy (SELECT user_id, search_picker_enabled FROM public.user_music_settings ORDER BY user_id) TO 'picker.csv' WITH (FORMAT csv)
COMMIT;
