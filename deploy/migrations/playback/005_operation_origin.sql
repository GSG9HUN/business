-- Apply in one transaction with the Playback host stopped.
DO $$
BEGIN
    IF current_database() <> 'playback_db' OR current_user = 'playback_runtime'
        OR (SELECT array_agg(version ORDER BY version) FROM public.playback_schema_migrations)
            IS DISTINCT FROM ARRAY[1,2,3,4] THEN
        RAISE EXCEPTION 'Expected playback_db schema 4';
    END IF;
END $$;

ALTER TABLE public.bot_control_commands ADD COLUMN origin_operation_id text;
ALTER TABLE public.playback_outbox RENAME COLUMN origin_command_id TO origin_operation_id;
-- Previous origins were server command IDs and must not match mobile request IDs.
UPDATE public.playback_outbox SET origin_operation_id = NULL WHERE origin_operation_id IS NOT NULL;

INSERT INTO public.playback_schema_migrations(version) VALUES (5);
