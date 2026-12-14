#!/usr/bin/env bash
# Run only inside a disposable postgres:16-bookworm fixture, once before startup and once after writers stop.
set -euo pipefail
export PGUSER=postgres
unset PGHOST PGPORT
[[ "$MS_DB_INIT" == fresh ]]
case "$POSTGRES_DB" in
    identity_db) history=identity_schema_migrations; versions=1 ;;
    playlist_db) history=playlist_schema_migrations; versions=1,2 ;;
    discovery_db) history=discovery_schema_migrations; versions=1,2,3 ;;
    playback_db) history=playback_cutover; versions=1 ;;
    *) exit 1 ;;
esac

schema() {
    pg_dump --schema-only "$1" | sed -e '/^\\restrict /d' -e '/^\\unrestrict /d' | sha256sum
}

snapshot() {
    psql -XAt -v ON_ERROR_STOP=1 -d "$1" <<'SQL'
SELECT format('SELECT %L, count(*), md5(coalesce(string_agg(h, %L ORDER BY h), %L))
    FROM (SELECT md5(to_jsonb(t)::text) AS h FROM public.%I AS t) rows_to_hash',
    tablename, '', '', tablename)
FROM pg_tables WHERE schemaname = 'public' ORDER BY tablename
\gexec
SELECT format('SELECT %L, last_value, is_called FROM public.%I', sequencename, sequencename)
FROM pg_sequences WHERE schemaname = 'public' ORDER BY sequencename
\gexec
SQL
}

actual=$(psql -XAt -v ON_ERROR_STOP=1 -d "$POSTGRES_DB" \
    -c "SELECT string_agg(version::text, ',' ORDER BY version) FROM public.$history")
[[ "$actual" == "$versions" ]] || { echo "Unexpected migration history in $POSTGRES_DB" >&2; exit 1; }
if [[ "$1" == baseline ]]; then
    schema "$POSTGRES_DB"
    exit 0
fi
[[ "$1" == restore ]]
scratch="restore_check_$$_$RANDOM"
createdb -T template0 "$scratch"
trap 'dropdb "$scratch"' EXIT
pg_dump --format=custom "$POSTGRES_DB" | pg_restore --exit-on-error --single-transaction --dbname="$scratch"
source_schema=$(schema "$POSTGRES_DB")
restored_schema=$(schema "$scratch")
[[ "$source_schema" == "$restored_schema" ]] || { echo "Restored schema mismatch in $POSTGRES_DB" >&2; exit 1; }
before=$(snapshot "$POSTGRES_DB")
after=$(snapshot "$scratch")
[[ -n "$before" && "$before" == "$after" ]] || { echo "Data or sequence mismatch in $POSTGRES_DB" >&2; exit 1; }
echo "$source_schema"
