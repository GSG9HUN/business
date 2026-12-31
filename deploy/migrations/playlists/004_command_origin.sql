\set ON_ERROR_STOP on
BEGIN;
DO $$
BEGIN
    IF current_database() <> 'playlist_db' OR current_user = 'playlist_runtime'
        OR (SELECT array_agg(version ORDER BY version) FROM public.playlist_schema_migrations)
            IS DISTINCT FROM ARRAY[1,2,3] THEN
        RAISE EXCEPTION 'Expected playlist_db schema 3';
    END IF;
END $$;

ALTER TABLE public.playlist_outbox ADD COLUMN origin_command_id text;
-- Only subsequent trigger inserts can inherit a transaction-local command ID.
ALTER TABLE public.playlist_outbox ALTER COLUMN origin_command_id
    SET DEFAULT NULLIF(current_setting('melodias.origin_command_id', true), '');

INSERT INTO public.playlist_schema_migrations(version) VALUES (4);
COMMIT;
