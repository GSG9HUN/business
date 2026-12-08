\set ON_ERROR_STOP on
BEGIN;
DO $$
BEGIN
    IF current_database() <> 'playlist_db' OR NOT EXISTS (
        SELECT FROM pg_roles WHERE rolname = 'playlist_verifier' AND rolcanlogin
        AND NOT (rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls)
    ) OR EXISTS (SELECT FROM pg_auth_members WHERE member = 'playlist_verifier'::regrole)
      OR EXISTS (SELECT FROM pg_database WHERE datdba = 'playlist_verifier'::regrole)
      OR EXISTS (SELECT FROM pg_class WHERE relowner = 'playlist_verifier'::regrole)
      OR EXISTS (SELECT FROM pg_namespace WHERE nspowner = 'playlist_verifier'::regrole) THEN
        RAISE EXCEPTION 'Expected an independent verifier login';
    END IF;
END $$;
REVOKE ALL ON DATABASE playlist_db FROM PUBLIC, playlist_verifier;
REVOKE ALL ON SCHEMA public FROM PUBLIC, playlist_verifier;
REVOKE ALL ON ALL TABLES IN SCHEMA public FROM PUBLIC, playlist_verifier;
REVOKE ALL ON ALL SEQUENCES IN SCHEMA public FROM PUBLIC, playlist_verifier;
GRANT CONNECT ON DATABASE playlist_db TO playlist_verifier;
GRANT USAGE ON SCHEMA public TO playlist_verifier;
GRANT SELECT ON playlists, playlist_tracks TO playlist_verifier;
COMMIT;
