#!/bin/sh
# Use a private, empty directory for each export. Keep the original digests with the migration record.
set -eu
umask 077
scripts=$(cd "$(dirname "$0")" && pwd)
if [ "$#" -ne 2 ] && [ "$#" -ne 3 ]; then
    echo 'Usage: sh bundle.sh forward|reverse|check|apply service=name [exact_target_for_apply]' >&2
    exit 2
fi
forward='playlists.csv tracks.csv snapshots.csv commands.csv manifest.csv'
reverse='playlists.csv tracks.csv snapshots.csv commands.csv closed.csv owner_manifest.csv'
sql() { psql -X -v ON_ERROR_STOP=1 -d "$connection" "$@"; }
connection=$2
case "$1" in
    forward|reverse)
        test "$#" -eq 2
        if [ -n "$(ls -A)" ]; then
            echo 'Export requires an empty directory.' >&2
            exit 1
        fi
        if [ "$1" = forward ]; then
            sql -f "$scripts/export.sql"
            sha256sum $forward > SHA256SUMS
        else
            sql -f "$scripts/export-owner.sql"
            sha256sum $reverse > SHA256SUMS
        fi
        ;;
    check|apply)
        # Compare the fixed file list, including names. Never interpret paths supplied by a manifest.
        actual=$(sha256sum $reverse)
        original=$(cd baseline && sha256sum $forward)
        if [ "$actual" != "$(cat SHA256SUMS)" ] || [ "$original" != "$(cat baseline/SHA256SUMS)" ]; then
            echo 'Export checksum mismatch. Recreate the bundle from the frozen source.' >&2
            exit 1
        fi
        if [ "$1" = apply ]; then
            test "$#" -eq 3 && test -n "$3" || { echo 'Supply the exact legacy database name.' >&2; exit 2; }
            sql -v apply_to="$3" -f "$scripts/rollback.sql"
        else
            test "$#" -eq 2
            sql -f "$scripts/rollback.sql"
        fi
        ;;
    *) echo 'Unknown bundle action.' >&2; exit 2 ;;
esac
