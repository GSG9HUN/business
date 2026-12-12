BEGIN;
DO $$
BEGIN
    IF current_database() <> 'discovery_db' OR current_user = 'discovery_runtime'
       OR (SELECT array_agg(version ORDER BY version) FROM public.discovery_schema_migrations)
          IS DISTINCT FROM ARRAY[1,2] THEN
        RAISE EXCEPTION 'Apply as Discovery migration owner after migrations 001 and 002';
    END IF;
END $$;

CREATE TABLE public.discovery_cutover (
    singleton boolean PRIMARY KEY DEFAULT true CHECK (singleton),
    transfer_id uuid NOT NULL UNIQUE,
    source_database text NOT NULL,
    active boolean NOT NULL DEFAULT false
);

CREATE VIEW public.discovery_status AS
    SELECT active, (SELECT array_agg(version ORDER BY version) FROM public.discovery_schema_migrations) AS versions
    FROM public.discovery_cutover;

REVOKE ALL ON public.discovery_cutover, public.discovery_status FROM PUBLIC, discovery_runtime;
GRANT SELECT ON public.discovery_status TO discovery_runtime;
REVOKE ALL ON public.favorite_track, public.user_music_settings FROM discovery_runtime;
INSERT INTO public.discovery_schema_migrations(version) VALUES (3);
COMMIT;
