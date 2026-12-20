\set ON_ERROR_STOP on
BEGIN;
DO $$
BEGIN
    IF current_database() <> 'playlist_db' OR NOT EXISTS (
        SELECT FROM pg_roles WHERE rolname = 'playlist_runtime' AND rolcanlogin
        AND NOT (rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls)
    ) OR EXISTS (
        SELECT FROM pg_auth_members WHERE member = 'playlist_runtime'::regrole
    ) OR EXISTS (
        SELECT FROM pg_database WHERE datdba = 'playlist_runtime'::regrole
    ) OR EXISTS (
        SELECT FROM pg_class WHERE relowner = 'playlist_runtime'::regrole
    ) OR EXISTS (
        SELECT FROM pg_namespace WHERE nspowner = 'playlist_runtime'::regrole
    ) THEN
        RAISE EXCEPTION 'Expected playlist_db and an unprivileged non-owner playlist_runtime login';
    END IF;
END $$;

REVOKE ALL ON DATABASE playlist_db FROM PUBLIC, playlist_runtime;
REVOKE ALL ON SCHEMA public FROM PUBLIC, playlist_runtime;
REVOKE ALL ON ALL TABLES IN SCHEMA public FROM PUBLIC, playlist_runtime;
REVOKE ALL ON ALL SEQUENCES IN SCHEMA public FROM PUBLIC, playlist_runtime;
GRANT CONNECT ON DATABASE playlist_db TO playlist_runtime;
GRANT USAGE ON SCHEMA public TO playlist_runtime;
GRANT SELECT ON playlist_event_heads, playlist_outbox TO playlist_runtime;
GRANT SELECT ON playlist_schema_migrations TO playlist_runtime;
GRANT SELECT, INSERT, UPDATE, DELETE ON playlists, playlist_tracks TO playlist_runtime;
GRANT SELECT, INSERT ON playlist_snapshot_receipts, playlist_command_receipts, playlist_closed_commands TO playlist_runtime;
GRANT USAGE ON SEQUENCE playlists_id_seq, playlist_tracks_id_seq TO playlist_runtime;
COMMIT;
