-- Apply as the schema owner in one transaction with the Playback host stopped.
DO $$
BEGIN
    IF current_database() <> 'playback_db' OR current_user = 'playback_runtime'
        OR (SELECT array_agg(version ORDER BY version) FROM public.playback_schema_migrations)
            IS DISTINCT FROM ARRAY[1,2] THEN
        RAISE EXCEPTION 'Expected playback_db schema 2';
    END IF;
END $$;

CREATE TABLE public.lavalink_owner (
    singleton boolean PRIMARY KEY CHECK (singleton),
    epoch bigint NOT NULL DEFAULT 0,
    origin text,
    session_id text,
    CHECK ((origin IS NULL) = (session_id IS NULL))
);
INSERT INTO public.lavalink_owner(singleton) VALUES (true);
REVOKE ALL ON public.lavalink_owner FROM PUBLIC;
GRANT SELECT, UPDATE ON public.lavalink_owner TO playback_runtime;
INSERT INTO public.playback_schema_migrations(version) VALUES (3);
