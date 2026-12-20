BEGIN;

DO $$
BEGIN
    IF current_database() <> 'discovery_db'
        OR current_user = 'discovery_runtime'
        OR NOT EXISTS (
            SELECT 1
            FROM public.discovery_schema_migrations
            WHERE version = 3
        )
    THEN
        RAISE EXCEPTION 'Invalid Discovery migration context';
    END IF;
END $$;

CREATE TABLE public.favorite_revisions (
    user_id numeric(20, 0) PRIMARY KEY,
    version bigint NOT NULL DEFAULT 0,
    updated_at_utc timestamptz NOT NULL DEFAULT now()
);

CREATE FUNCTION public.update_favorite_revision()
RETURNS trigger
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = pg_catalog, public
AS $$
DECLARE
    affected_user_id numeric(20, 0);
BEGIN
    IF TG_OP = 'DELETE' THEN
        affected_user_id := OLD.user_id;
    ELSE
        affected_user_id := NEW.user_id;
    END IF;

    INSERT INTO public.favorite_revisions (
        user_id,
        version,
        updated_at_utc
    )
    VALUES (
        affected_user_id,
        1,
        now()
    )
    ON CONFLICT (user_id)
    DO UPDATE SET
        version = public.favorite_revisions.version + 1,
        updated_at_utc = now();

    RETURN NULL;
END;
$$;

REVOKE ALL ON FUNCTION public.update_favorite_revision()
FROM PUBLIC;

CREATE TRIGGER favorite_revision_changed
AFTER INSERT OR DELETE
ON public.favorite_track
FOR EACH ROW
EXECUTE FUNCTION public.update_favorite_revision();

REVOKE ALL ON public.favorite_revisions FROM PUBLIC;

GRANT SELECT ON public.favorite_revisions
TO discovery_runtime;

INSERT INTO public.discovery_schema_migrations(version)
VALUES (4);

COMMIT;