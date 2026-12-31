BEGIN;

DO $$
BEGIN
    IF current_database() <> 'identity_db' OR current_user = 'identity_runtime'
        OR NOT EXISTS (SELECT 1 FROM public.identity_schema_migrations WHERE version = 2)
    THEN
        RAISE EXCEPTION 'Invalid Identity migration context';
    END IF;
END $$;

-- Existing guilds remain visible until the Discord host reconciles its READY inventory.
ALTER TABLE public.guild_data
    ADD COLUMN bot_present boolean NOT NULL DEFAULT true,
    ADD COLUMN membership_generation bigint NOT NULL DEFAULT 0;

ALTER TABLE public.guild_list_revisions
    ADD COLUMN membership_version bigint NOT NULL DEFAULT 0;

-- Keep the existing trigger. An update of last_seen_at_utc alone is not a UI change.
CREATE OR REPLACE FUNCTION public.update_guild_list_revision()
RETURNS trigger
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = pg_catalog, public
AS $$
DECLARE
    affected numeric(20,0);
    membership_delta bigint := 1;
BEGIN
    IF TG_OP = 'UPDATE' THEN
        IF OLD.guild_id = NEW.guild_id AND OLD.discord_user_id = NEW.discord_user_id THEN
            IF (OLD.name, OLD.icon_hash, OLD.permissions, OLD.is_owner)
                IS NOT DISTINCT FROM (NEW.name, NEW.icon_hash, NEW.permissions, NEW.is_owner) THEN
                RETURN NULL;
            END IF;
            membership_delta := 0;
        ELSIF OLD.discord_user_id <> NEW.discord_user_id THEN
            INSERT INTO public.guild_list_revisions AS r (user_id, version, membership_version)
            VALUES (OLD.discord_user_id, 1, 1)
            ON CONFLICT (user_id) DO UPDATE SET version = r.version + 1,
                membership_version = r.membership_version + 1, updated_at_utc = now();
        END IF;
    END IF;

    affected := CASE WHEN TG_OP = 'DELETE' THEN OLD.discord_user_id ELSE NEW.discord_user_id END;
    INSERT INTO public.guild_list_revisions AS r (user_id, version, membership_version)
    VALUES (affected, 1, membership_delta)
    ON CONFLICT (user_id) DO UPDATE SET version = r.version + 1,
        membership_version = r.membership_version + EXCLUDED.membership_version,
        updated_at_utc = now();
    RETURN NULL;
END;
$$;

INSERT INTO public.identity_schema_migrations(version) VALUES (3);
COMMIT;
