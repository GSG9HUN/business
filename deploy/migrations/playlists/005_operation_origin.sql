\set ON_ERROR_STOP on
BEGIN;
DO $$
BEGIN
    IF current_database() <> 'playlist_db' OR current_user = 'playlist_runtime'
        OR (SELECT array_agg(version ORDER BY version) FROM public.playlist_schema_migrations)
            IS DISTINCT FROM ARRAY[1,2,3,4] THEN
        RAISE EXCEPTION 'Expected playlist_db schema 4';
    END IF;
END $$;

ALTER TABLE public.playlist_outbox RENAME COLUMN origin_command_id TO origin_operation_id;
ALTER TABLE public.playlist_outbox ALTER COLUMN origin_operation_id
    SET DEFAULT NULLIF(current_setting('melodias.origin_operation_id', true), '');
-- Previous origins were server command IDs and must not match mobile request IDs.
UPDATE public.playlist_outbox SET origin_operation_id = NULL WHERE origin_operation_id IS NOT NULL;

INSERT INTO public.playlist_schema_migrations(version) VALUES (5);
COMMIT;
