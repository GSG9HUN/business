BEGIN;
DO $$
BEGIN
    IF current_database() <> 'discovery_db' OR NOT EXISTS (
        SELECT FROM pg_roles
        WHERE rolname = 'discovery_runtime' AND rolcanlogin AND NOT rolsuper
          AND NOT rolcreatedb AND NOT rolcreaterole AND NOT rolreplication AND NOT rolbypassrls
          AND NOT pg_has_role(oid, (SELECT datdba FROM pg_database WHERE datname = current_database()), 'MEMBER')
    ) OR current_user = 'discovery_runtime' THEN
        RAISE EXCEPTION 'Apply as a migration owner on discovery_db with a restricted discovery_runtime login';
    END IF;
END $$;

CREATE TABLE public.discovery_schema_migrations (
    version integer PRIMARY KEY,
    applied_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE public.user_music_settings (
    user_id numeric(20,0) PRIMARY KEY CHECK (user_id BETWEEN 1 AND 18446744073709551615),
    search_picker_enabled boolean NOT NULL DEFAULT false
);

REVOKE CREATE ON SCHEMA public FROM PUBLIC;
REVOKE ALL ON public.discovery_schema_migrations, public.user_music_settings FROM PUBLIC, discovery_runtime;
GRANT CONNECT ON DATABASE discovery_db TO discovery_runtime;
GRANT USAGE ON SCHEMA public TO discovery_runtime;
GRANT SELECT, INSERT, UPDATE (search_picker_enabled) ON public.user_music_settings TO discovery_runtime;
INSERT INTO public.discovery_schema_migrations(version) VALUES (1);
COMMIT;
