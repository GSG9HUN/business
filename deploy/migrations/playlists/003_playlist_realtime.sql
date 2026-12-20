\set ON_ERROR_STOP on
BEGIN;
DO $$
BEGIN
    IF current_database() <> 'playlist_db' OR
       (SELECT array_agg(version ORDER BY version) FROM public.playlist_schema_migrations)
           IS DISTINCT FROM ARRAY[1,2] THEN
        RAISE EXCEPTION 'Expected playlist_db schema versions 1,2';
    END IF;
END $$;

CREATE TABLE public.playlist_event_heads (
    guild_id numeric(20,0) PRIMARY KEY,
    version bigint NOT NULL CHECK (version > 0)
);

-- Deletions must survive the parent row, so there is deliberately no playlist FK.
CREATE TABLE public.playlist_outbox (
    guild_id numeric(20,0) NOT NULL,
    version bigint NOT NULL,
    playlist_id bigint NOT NULL,
    event_name text NOT NULL CHECK (event_name IN
        ('PlaylistCreated','PlaylistUpdated','PlaylistDeleted','PlaylistTracksChanged')),
    writer_xid xid8 NOT NULL,
    PRIMARY KEY (guild_id, version)
);
CREATE INDEX playlist_outbox_writer ON public.playlist_outbox (guild_id, playlist_id, writer_xid);

CREATE FUNCTION public.capture_playlist_event() RETURNS trigger
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog, pg_temp AS $$
DECLARE
    g numeric(20,0);
    p bigint;
    v bigint;
    event text;
    retention CONSTANT integer := 512;
BEGIN
    IF TG_OP = 'UPDATE' THEN
        IF NEW IS NOT DISTINCT FROM OLD THEN RETURN NULL; END IF;
    END IF;
    IF TG_TABLE_NAME = 'playlists' THEN
        IF TG_OP = 'DELETE' THEN
            g := OLD.guild_id;
            p := OLD.id;
            event := 'PlaylistDeleted';
        ELSE
            g := NEW.guild_id;
            p := NEW.id;
            event := CASE WHEN TG_OP = 'INSERT' THEN 'PlaylistCreated' ELSE 'PlaylistUpdated' END;
        END IF;
    ELSE
        p := CASE WHEN TG_OP = 'DELETE' THEN OLD.playlist_id ELSE NEW.playlist_id END;
        SELECT guild_id INTO g FROM public.playlists WHERE id = p;
        -- A cascading parent delete already produced PlaylistDeleted.
        IF NOT FOUND THEN RETURN NULL; END IF;
        event := 'PlaylistTracksChanged';
    END IF;

    -- Reordering tracks can touch many rows twice. Publish one invalidation per playlist.
    SELECT version INTO v FROM public.playlist_outbox
        WHERE guild_id = g AND playlist_id = p AND writer_xid = pg_current_xact_id();
    IF FOUND THEN
        IF event = 'PlaylistDeleted' THEN
            UPDATE public.playlist_outbox SET event_name = event WHERE guild_id = g AND version = v;
        END IF;
        RETURN NULL;
    END IF;

    INSERT INTO public.playlist_event_heads AS h (guild_id, version) VALUES (g, 1)
        ON CONFLICT (guild_id) DO UPDATE SET version = h.version + 1
        RETURNING version INTO v;
    INSERT INTO public.playlist_outbox (guild_id, version, playlist_id, event_name, writer_xid)
        VALUES (g, v, p, event, pg_current_xact_id());
    DELETE FROM public.playlist_outbox WHERE guild_id = g AND version <= v - retention;
    RETURN NULL;
END $$;

REVOKE ALL ON FUNCTION public.capture_playlist_event() FROM PUBLIC;
CREATE TRIGGER playlist_change AFTER INSERT OR UPDATE OR DELETE ON public.playlists
    FOR EACH ROW EXECUTE FUNCTION public.capture_playlist_event();
CREATE TRIGGER playlist_track_change AFTER INSERT OR UPDATE OR DELETE ON public.playlist_tracks
    FOR EACH ROW EXECUTE FUNCTION public.capture_playlist_event();
GRANT SELECT ON public.playlist_event_heads, public.playlist_outbox TO playlist_runtime;
INSERT INTO public.playlist_schema_migrations(version) VALUES (3);
COMMIT;