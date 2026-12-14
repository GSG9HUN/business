#!/usr/bin/env bash
# PostgreSQL entrypoint sources non-executable scripts. Keep variables and error options local.
(
    set -euo pipefail
    case "$MS_DB_INIT" in
        fresh|import) ;;
        *) echo "Choose fresh or import for MS_DB_INIT" >&2; exit 1 ;;
    esac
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
            "${sql[@]}" -f /migration/001_initial_schema.sql -f /migration/grant_runtime.sql
            ;;
        playlist_db)
            "${sql[@]}" -f /migration/001_initial_schema.sql -f /migration/002_command_closure.sql -f /migration/grant_runtime.sql
            ;;
        discovery_db)
            "${sql[@]}" -f /migration/001_search_picker.sql -f /migration/002_favorites.sql -f /migration/003_cutover.sql
            if [[ "$MS_DB_INIT" == fresh ]]; then
                "${sql[@]}" -1 -f /local/empty-discovery.sql
            fi
            ;;
        playback_db)
            # cutover.sh prepare owns schema creation on import targets.
            if [[ "$MS_DB_INIT" == fresh ]]; then
                "${sql[@]}" -1 -f /migration/001_initial_schema.sql -f /migration/activate.sql
            fi
            ;;
    esac

    touch "$PGDATA/.mm-$MS_DB_INIT"
    if [[ "$MS_DB_INIT" == fresh ]]; then
        touch "$PGDATA/.mm-ready"
    fi
)
