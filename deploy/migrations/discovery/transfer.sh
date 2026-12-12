#!/bin/sh
set -eu
umask 077
scripts=$(cd "$(dirname "$0")" && pwd)
action=$1
database=$2
bundle=$3

# Fixed filenames and order. The expected digest must come from the separate migration record.
digest() {
    (cd "$1" && sha256sum favorites.csv picker.csv manifest.csv) > "$work/hashes" || exit 1
    sum=$(sha256sum "$work/hashes") || exit 1
    printf '%s\n' "${sum%% *}"
}

verify() {
    mkdir "$3"
    cp "$1/favorites.csv" "$1/picker.csv" "$1/manifest.csv" "$3/"
    actual=$(digest "$3")
    if [ "$actual" != "$2" ]; then
        echo 'Discovery bundle checksum mismatch' >&2
        exit 1
    fi
}

work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
case "$action" in
    export|reverse)
        mkdir "$bundle"
        reverse=false
        if [ "$action" = reverse ]; then reverse=true; fi
        (cd "$bundle" && psql -qX -v ON_ERROR_STOP=1 -d "$database" -v reverse="$reverse" -f "$scripts/export.sql") >&2
        digest "$bundle"
        ;;
    import)
        verify "$bundle" "$4" "$work/current"
        cd "$work/current"
        psql -qX -v ON_ERROR_STOP=1 -d "$database" -f "$scripts/cutover.sql"
        ;;
    rollback)
        verify "$bundle" "$4" "$work/current"
        verify "$5" "$6" "$work/current/original"
        apply=false
        if [ "$#" -eq 7 ] && [ "$7" = --commit ]; then
            apply=true
        elif [ "$#" -ne 6 ]; then
            echo 'Only --commit may follow the two verified bundles' >&2
            exit 1
        fi
        cd "$work/current"
        psql -qX -v ON_ERROR_STOP=1 -d "$database" -v apply="$apply" -f "$scripts/rollback.sql"
        echo "Discovery reverse parity verified. Commit = $apply"
        ;;
    *) echo 'Expected export, import, reverse or rollback' >&2; exit 1 ;;
esac
