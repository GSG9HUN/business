#!/bin/sh
# Sourced by the official PostgreSQL image on an empty rehearsal volume.
psql -X -v ON_ERROR_STOP=1 -U postgres -d playlist_db <<'SQL'
\getenv verifier_password PLAYLIST_VERIFY_PASSWORD
CREATE ROLE playlist_verifier LOGIN PASSWORD :'verifier_password';
CREATE ROLE playlist_runtime LOGIN;
REVOKE CONNECT ON DATABASE postgres FROM PUBLIC;
REVOKE CONNECT ON DATABASE template1 FROM PUBLIC;
\i /migration/001_initial_schema.sql
\i /migration/002_command_closure.sql
\i /migration/grant_runtime.sql
\i /migration/grant_verifier.sql
SQL
