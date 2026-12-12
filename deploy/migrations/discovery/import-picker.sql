\set ON_ERROR_STOP on
BEGIN;
DO $$
BEGIN
    IF current_database() <> 'discovery_db' OR current_user = 'discovery_runtime' THEN
        RAISE EXCEPTION 'Import as a migration owner on discovery_db';
    END IF;
END $$;
CREATE TEMP TABLE incoming (LIKE public.user_music_settings INCLUDING ALL) ON COMMIT DROP;
\copy incoming (user_id, search_picker_enabled) FROM 'picker.csv' WITH (FORMAT csv)
LOCK TABLE public.user_music_settings IN ACCESS EXCLUSIVE MODE;
INSERT INTO public.user_music_settings (user_id, search_picker_enabled)
SELECT user_id, search_picker_enabled FROM incoming ON CONFLICT (user_id) DO NOTHING;
DO $$
BEGIN
    IF EXISTS (
        SELECT FROM incoming i FULL JOIN public.user_music_settings d USING (user_id)
        WHERE i.search_picker_enabled IS DISTINCT FROM d.search_picker_enabled
    ) THEN
        RAISE EXCEPTION 'Picker values or keys differ. Aborting import';
    END IF;
END $$;
COMMIT;
