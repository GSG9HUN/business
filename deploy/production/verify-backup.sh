#!/usr/bin/env bash
# Restore into fresh scratch databases. Never replace a service database.
source "$(dirname "$0")/common.sh"
[[ $# == 1 && "$1" =~ ^[0-9]{8}T[0-9]{6}Z-[a-zA-Z0-9]{8}$ ]] || {
    echo 'Usage: verify-backup.sh BACKUP_DIRECTORY_NAME' >&2
    exit 2
}
lock_operations
cd "$home/backups/$1"
# Verify exactly the expected four archives, ignoring no missing entries.
for owner in "${databases[@]}"; do
    sha256sum -- "${owner}_db.dump"
done | LC_ALL=C sort -k2 | diff -u SHA256SUMS -
for owner in "${databases[@]}"; do
    (
        db_exec=("${stack[@]}" exec -T "$owner-db")
        scratch="verify_${BASHPID}_${RANDOM}"
        "${db_exec[@]}" createdb -U postgres -T template0 "$scratch"
        trap '"${db_exec[@]}" dropdb -U postgres "$scratch"' EXIT
        "${db_exec[@]}" pg_restore -U postgres --exit-on-error --single-transaction \
            --dbname="$scratch" < "${owner}_db.dump"
        versions=$("${db_exec[@]}" psql -XAt -U postgres -d "$scratch" -v ON_ERROR_STOP=1 \
            -c "SELECT string_agg(version::text, ',' ORDER BY version) FROM ${owner}_schema_migrations")
        case "$owner:$versions" in
            identity:1,2|identity:1,2,3|playback:1|playback:1,2|playback:1,2,3|playback:1,2,3,4|playback:1,2,3,4,5|discovery:1,2,3,4|discovery:1,2,3,4,5|playlist:1,2|playlist:1,2,3|playlist:1,2,3,4|playlist:1,2,3,4,5)
                echo "Restored $owner schema $versions"
                ;;
            *)
                echo "Unexpected schema in $owner backup" >&2
                exit 1
                ;;
        esac
    )
done
