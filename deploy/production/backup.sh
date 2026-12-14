#!/usr/bin/env bash
# Publish only complete, readable sets. Each database has its own snapshot.
source "$(dirname "$0")/common.sh"
lock_operations
backup_root="$home/backups"
mkdir -p "$backup_root"
work=$(mktemp -d "$backup_root/.partial.XXXXXXXX")
trap 'rm -rf -- "$work"' EXIT
for owner in "${databases[@]}"; do
    db="${owner}_db"
    db_exec=("${stack[@]}" exec -T "$owner-db")
    "${db_exec[@]}" pg_dump -U postgres --format=custom "$db" > "$work/$db.dump"
    "${db_exec[@]}" pg_restore --exit-on-error --file=/dev/null < "$work/$db.dump"
done
(
    cd "$work"
    export LC_ALL=C
    sha256sum -- *.dump > SHA256SUMS
    sha256sum --check --strict SHA256SUMS
)
target="$backup_root/$(date -u +%Y%m%dT%H%M%SZ)-${work##*.}"
mv -T "$work" "$target"
trap - EXIT
echo "Backup complete: $target"
# Only rotate sets named by this script, and only after a successful backup.
find "$backup_root" -regextype posix-extended -mindepth 1 -maxdepth 1 -type d \
    -regex '.*/[0-9]{8}T[0-9]{6}Z-[a-zA-Z0-9]{8}' -mtime +13 -exec rm -rf -- {} +
