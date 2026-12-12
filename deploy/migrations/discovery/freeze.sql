\set ON_ERROR_STOP on
BEGIN;
SET LOCAL lock_timeout = '10s';
DO $$
BEGIN
    IF current_database() <> 'discovery_db' OR current_user = 'discovery_runtime' THEN
        RAISE EXCEPTION 'Freeze as the Discovery migration owner';
    END IF;
END $$;
LOCK TABLE public.discovery_cutover, public.favorite_track, public.user_music_settings IN ACCESS EXCLUSIVE MODE;
REVOKE ALL ON public.favorite_track, public.user_music_settings FROM discovery_runtime;
UPDATE public.discovery_cutover SET active = false;
COMMIT;
