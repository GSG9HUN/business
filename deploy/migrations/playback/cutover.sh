#!/usr/bin/env bash
# Use libpq service names or database names and a protected PGPASSFILE.
set -euo pipefail
umask 077
here=$(cd "$(dirname "$0")" && pwd)
: "${LEGACY_DB:?}" "${PLAYBACK_DB:?}" "${ARTIFACTS:?}"
mkdir -p "$ARTIFACTS"
cd "$ARTIFACTS"
source_db() { psql -X -v ON_ERROR_STOP=1 -d "$LEGACY_DB" "$@"; }
target_db() { psql -X -v ON_ERROR_STOP=1 -d "$PLAYBACK_DB" "$@"; }

export_data() (
    mkdir "$2"
    cd "$2"
    "$1" -1 -c 'SET TRANSACTION ISOLATION LEVEL REPEATABLE READ, READ ONLY' \
        -f "$here/export.sql" -f "$here/sequences.sql"
    sha256sum ./*.csv > hashes
)

verify_data() {
    test "$(source_db -Atc 'SELECT count(*) FROM playback_frozen')" = 1
    test "$(target_db -Atc 'SELECT count(*) FROM playback_cutover WHERE NOT activated AND activated_at IS NULL')" = 1
    test "$(target_db -At -v gateway_role="${GATEWAY_ROLE:?}" -v bot_role="${BOT_ROLE:?}" <<'SQL'
SELECT count(*) FROM pg_roles WHERE rolname IN (:'gateway_role', :'bot_role')
    AND has_database_privilege(oid, current_database(), 'CONNECT');
SQL
)" = 0
    local check
    check=$(mktemp -d ./check.XXXXXX)
    export_data source_db "$check/source"
    export_data target_db "$check/target"
    cmp final/hashes "$check/source/hashes"
    cmp final/hashes "$check/target/hashes"
    for seq in final/*.seq; do
        local name=${seq##*/}
        cmp "$seq" "$check/source/$name"
        if ! awk -F, 'NR==1 { a=$1; b=$2; next } $1<a || ($1==a && b=="t" && $2!="t") {exit 1}' \
            "$seq" "$check/target/$name"; then
            echo "Sequence went backwards: $name" >&2
            exit 1
        fi
    done
    echo 'All 13 Playback tables match. Sequence floors verified.'
}

case "${1:-}" in
    prepare)
        test ! -e before.dump
        source_db -f "$here/inventory.sql" > inventory-before.txt
        pg_dump -Fc -d "$LEGACY_DB" -f before.dump
        pg_restore --list before.dump > before.list
        export_data source_db initial
        target_db -1 -f "$here/001_initial_schema.sql"
        ;;
    freeze)
        test -s before.dump
        source_db -f "$here/inventory.sql" > inventory-final.txt
        source_db -1 -v bot_role="${BOT_ROLE:?}" -v gateway_role="${GATEWAY_ROLE:?}" -f "$here/freeze.sql"
        ;;
    transfer)
        test "$(source_db -Atc 'SELECT count(*) FROM playback_frozen')" = 1
        export_data source_db final
        # A complete replacement snapshot also includes deletes during the drain.
        diff -U0 initial/hashes final/hashes > delta.txt || test $? = 1
        (cd final && target_db -1 -f "$here/import.sql")
        verify_data
        ;;
    verify) verify_data ;;
    activate)
        verify_data
        target_db -1 -f "$here/activate.sql"
        ;;
    *) echo "Usage: $0 prepare|freeze|transfer|verify|activate" >&2; exit 2 ;;
esac
