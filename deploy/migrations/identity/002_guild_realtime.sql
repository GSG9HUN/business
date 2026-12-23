BEGIN;

DO $$
BEGIN
    IF current_database() <> 'identity_db'
        OR current_user = 'identity_runtime'
        OR NOT EXISTS (
            SELECT 1
            FROM public.identity_schema_migrations
            WHERE version = 1
        )
    THEN
        RAISE EXCEPTION 'Invalid Identity migration context';
    END IF;
END $$;

CREATE TABLE public.guild_list_revisions (
    user_id numeric(20, 0) PRIMARY KEY,
    version bigint NOT NULL DEFAULT 0,
    updated_at_utc timestamptz NOT NULL DEFAULT now()
);

CREATE FUNCTION public.update_guild_list_revision()
RETURNS trigger
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = pg_catalog, public
AS $$
DECLARE
    affected_user_id numeric(20, 0);
BEGIN
    IF TG_OP = 'UPDATE' THEN
        IF OLD.name IS NOT DISTINCT FROM NEW.name
            AND OLD.icon_hash IS NOT DISTINCT FROM NEW.icon_hash
            AND OLD.permissions IS NOT DISTINCT FROM NEW.permissions
            AND OLD.is_owner IS NOT DISTINCT FROM NEW.is_owner
            AND OLD.guild_id = NEW.guild_id
            AND OLD.discord_user_id = NEW.discord_user_id
        THEN
            RETURN NULL;
        END IF;
    END IF;

    IF TG_OP = 'DELETE' THEN
        affected_user_id := OLD.discord_user_id;
    ELSE
        affected_user_id := NEW.discord_user_id;
    END IF;

    INSERT INTO public.guild_list_revisions (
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
        version = public.guild_list_revisions.version + 1,
        updated_at_utc = now();

    IF TG_OP = 'UPDATE'
        AND OLD.discord_user_id <> NEW.discord_user_id
    THEN
        INSERT INTO public.guild_list_revisions (
            user_id,
            version,
            updated_at_utc
        )
        VALUES (
            OLD.discord_user_id,
            1,
            now()
        )
        ON CONFLICT (user_id)
        DO UPDATE SET
            version = public.guild_list_revisions.version + 1,
            updated_at_utc = now();
    END IF;

    RETURN NULL;
END;
$$;

REVOKE ALL ON FUNCTION public.update_guild_list_revision()
FROM PUBLIC;

CREATE TRIGGER guild_list_revision_changed
AFTER INSERT OR UPDATE OR DELETE
ON public.user_guilds
FOR EACH ROW
EXECUTE FUNCTION public.update_guild_list_revision();

REVOKE ALL ON public.guild_list_revisions FROM PUBLIC;

GRANT SELECT ON public.guild_list_revisions
TO identity_runtime;

INSERT INTO public.identity_schema_migrations(version)
VALUES (2);

COMMIT;