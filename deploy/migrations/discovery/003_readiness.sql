BEGIN;
DO $$
BEGIN
    IF current_database() <> 'discovery_db' OR current_user = 'discovery_runtime'
       OR (SELECT array_agg(version ORDER BY version) FROM public.discovery_schema_migrations)
          IS DISTINCT FROM ARRAY[1,2] THEN
        RAISE EXCEPTION 'Apply as Discovery migration owner after migrations 001 and 002';
    END IF;
END $$;

-- Keep schema history private. The runtime can inspect only the installed versions.
CREATE VIEW public.discovery_status AS
    SELECT array_agg(version ORDER BY version) AS installed_versions
    FROM public.discovery_schema_migrations;
REVOKE ALL ON public.discovery_status FROM PUBLIC, discovery_runtime;
GRANT SELECT ON public.discovery_status TO discovery_runtime;
INSERT INTO public.discovery_schema_migrations(version) VALUES (3);
COMMIT;
