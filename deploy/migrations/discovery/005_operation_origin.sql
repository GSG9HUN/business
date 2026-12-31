BEGIN;
DO $$
BEGIN
    IF current_database() <> 'discovery_db' OR current_user = 'discovery_runtime'
        OR (SELECT array_agg(version ORDER BY version) FROM public.discovery_schema_migrations)
            IS DISTINCT FROM ARRAY[1,2,3,4] THEN
        RAISE EXCEPTION 'Expected discovery_db schema 4';
    END IF;
END $$;

-- Keep one origin per version so a second device cannot hide a change between polls.
ALTER TABLE public.favorite_revisions ADD COLUMN origins text[] NOT NULL DEFAULT '{}';

CREATE OR REPLACE FUNCTION public.update_favorite_revision()
RETURNS trigger
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog, pg_temp AS $$
DECLARE
    affected_user_id numeric(20, 0);
    origin text := NULLIF(current_setting('melodias.origin_operation_id', true), '');
    history_limit CONSTANT integer := 32;
BEGIN
    affected_user_id := CASE WHEN TG_OP = 'DELETE' THEN OLD.user_id ELSE NEW.user_id END;

    INSERT INTO public.favorite_revisions AS revisions (user_id, version, updated_at_utc, origins)
    VALUES (affected_user_id, 1, now(), ARRAY[origin])
    ON CONFLICT (user_id) DO UPDATE SET
        version = revisions.version + 1,
        updated_at_utc = now(),
        origins = (ARRAY[origin] || revisions.origins)[1:history_limit];

    RETURN NULL;
END $$;

INSERT INTO public.discovery_schema_migrations(version) VALUES (5);
COMMIT;
