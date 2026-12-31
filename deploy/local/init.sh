#!/usr/bin/env bash
# PostgreSQL entrypoint sources non-executable scripts. Keep variables and error options local.
(
    set -euo pipefail
    case "$POSTGRES_DB" in
        identity_db|playlist_db|discovery_db|playback_db) ;;
        *) exit 1 ;;
    esac
    runtime="${POSTGRES_DB%_db}_runtime"
    sql=(psql -X -v ON_ERROR_STOP=1 -U postgres -d "$POSTGRES_DB")
    "${sql[@]}" -v role="$runtime" -v db="$POSTGRES_DB" <<'SQL'
\getenv pass RUNTIME_PASSWORD
CREATE ROLE :"role" LOGIN PASSWORD :'pass';
REVOKE CONNECT ON DATABASE postgres, template1 FROM PUBLIC;
REVOKE ALL ON DATABASE :"db" FROM PUBLIC;
SQL

    case "$POSTGRES_DB" in
        identity_db)
            "${sql[@]}" -f /migration/001_initial_schema.sql  -f /migration/002_guild_realtime.sql -f /migration/003_guild_membership.sql -f /migration/grant_runtime.sql
            ;;
        playlist_db)
            "${sql[@]}" -f /migration/001_initial_schema.sql -f /migration/002_command_closure.sql -f /migration/003_playlist_realtime.sql -f /migration/004_command_origin.sql -f /migration/005_operation_origin.sql -f /migration/grant_runtime.sql
            ;;
        discovery_db)
            "${sql[@]}" -f /migration/001_search_picker.sql -f /migration/002_favorites.sql -f /migration/003_readiness.sql -f /migration/004_favorite_realtime.sql -f /migration/005_operation_origin.sql
            ;;
        playback_db)
             "${sql[@]}" -1 -f /migration/001_initial_schema.sql -f /migration/grant_runtime.sql -f /migration/002_realtime_payload.sql -f /migration/003_lavalink_owner.sql -f /migration/004_command_origin.sql -f /migration/005_operation_origin.sql
            ;;
    esac

    touch "$PGDATA/.mm-ready"
)
