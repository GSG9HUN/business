#!/usr/bin/env bash
# Run only after comparing the frozen source, four target inventories and rollback evidence.
set -euo pipefail
cd "$(dirname "$0")/../.."
if [[ $# != 2 || "$1" != --verified || -z "$2" ]]; then
    echo "Usage: bash deploy/local/release-import.sh --verified PROJECT" >&2
    exit 2
fi
compose=(docker compose --env-file .env.microservices -p "$2" -f docker-compose.microservices.yaml -f deploy/local/import.yaml)
databases=(identity-db playlist-db discovery-db playback-db)
for service in "${databases[@]}"; do
    "${compose[@]}" exec -T "$service" bash -eu <<'CHECK'
test "$MS_DB_INIT" = import
test -f "$PGDATA/.mm-import"
case "$POSTGRES_DB" in
    identity_db) check='SELECT array_agg(version ORDER BY version) = ARRAY[1] FROM identity_schema_migrations' ;;
    playlist_db) check='SELECT array_agg(version ORDER BY version) = ARRAY[1,2] FROM playlist_schema_migrations' ;;
    discovery_db) check="SELECT active AND versions = ARRAY[1,2,3] FROM discovery_status" ;;
    playback_db) check='SELECT activated FROM playback_cutover WHERE version = 1' ;;
    *) exit 1 ;;
esac
export PGPASSWORD="$RUNTIME_PASSWORD"
test "$(psql -XAt -h 127.0.0.1 -v ON_ERROR_STOP=1 -U "${POSTGRES_DB%_db}_runtime" -d "$POSTGRES_DB" -c "$check")" = t
CHECK
done

for service in "${databases[@]}"; do
    "${compose[@]}" exec -T "$service" sh -ec 'test -f "$PGDATA/.mm-import" && touch "$PGDATA/.mm-ready"'
done
echo "Import released. Stop the transfer stack without deleting volumes before starting the private stack."
