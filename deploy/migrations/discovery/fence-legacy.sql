\set ON_ERROR_STOP on
-- Run once per stopped application login. Preserve its original grants separately.
BEGIN;
SET LOCAL lock_timeout = '10s';
SELECT set_config('discovery.writer', :'writer', true), set_config('discovery.target', :'target', true);
DO $$
DECLARE
    app_role name := current_setting('discovery.writer');
BEGIN
    IF current_database() <> current_setting('discovery.target') OR current_database() = 'discovery_db'
        OR current_user = app_role OR NOT EXISTS (SELECT FROM pg_roles WHERE rolname = app_role
            AND rolcanlogin AND NOT rolsuper AND NOT rolcreaterole)
        OR EXISTS (SELECT FROM pg_class WHERE oid IN ('public.favorite_track'::regclass,
                   'public.user_music_settings'::regclass, 'public.favorite_track_id_seq'::regclass)
                   AND pg_has_role(app_role, relowner, 'MEMBER'))
        OR EXISTS (SELECT FROM pg_stat_activity WHERE datname = current_database() AND usename = app_role) THEN
        RAISE EXCEPTION 'Check database, stop application sessions and use a separate restricted login';
    END IF;
END $$;
LOCK TABLE public.favorite_track, public.user_music_settings IN ACCESS EXCLUSIVE MODE;
REVOKE ALL ON public.favorite_track, public.user_music_settings FROM :"writer";
REVOKE ALL ON SEQUENCE public.favorite_track_id_seq FROM :"writer";
DO $$
DECLARE
    app_role name := current_setting('discovery.writer');
BEGIN
    IF has_any_column_privilege(app_role,'public.favorite_track','INSERT,UPDATE')
        OR has_any_column_privilege(app_role,'public.user_music_settings','INSERT,UPDATE')
        OR has_table_privilege(app_role,'public.favorite_track','DELETE,TRUNCATE')
        OR has_table_privilege(app_role,'public.user_music_settings','DELETE,TRUNCATE')
        OR has_sequence_privilege(app_role,'public.favorite_track_id_seq','USAGE,UPDATE') THEN
        RAISE EXCEPTION 'Legacy role retains effective write access. Resolve ownership or inherited permissions first';
    END IF;
END $$;
COMMIT;
