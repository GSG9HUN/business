-- Apply as the schema owner in one transaction with Playback stopped.
DO $$
BEGIN
    IF current_database() <> 'playback_db' OR current_user = 'playback_runtime'
        OR (SELECT array_agg(version ORDER BY version) FROM public.playback_schema_migrations)
            IS DISTINCT FROM ARRAY[1,2,3] THEN
        RAISE EXCEPTION 'Expected playback_db schema 3';
    END IF;
END $$;

ALTER TABLE public.playback_outbox ADD COLUMN origin_command_id text;

INSERT INTO public.playback_schema_migrations(version) VALUES (4);
