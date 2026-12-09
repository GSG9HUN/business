#!/bin/sh
# Run as the migration operator against frozen inventories. Each connection only needs a SELECT.
set -eu
if [ "$#" -ne 2 ]; then
    echo 'Usage: sh verify-guilds.sh service=playlist_audit service=identity_audit' >&2
    exit 2
fi
umask 077
export LC_ALL=C
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
psql -X -qAt -v ON_ERROR_STOP=1 -d "$1" >"$work/lists" <<'SQL'
BEGIN READ ONLY;
DO $$ BEGIN
    IF current_database() <> 'playlist_db' THEN RAISE EXCEPTION 'Expected playlist_db'; END IF;
END $$;
SELECT DISTINCT guild_id FROM public.playlists;
COMMIT;
SQL
psql -X -qAt -v ON_ERROR_STOP=1 -d "$2" >"$work/guilds" <<'SQL'
BEGIN READ ONLY;
DO $$ BEGIN
    IF current_database() <> 'identity_db' THEN RAISE EXCEPTION 'Expected identity_db'; END IF;
END $$;
SELECT guild_id FROM public.guild_data;
COMMIT;
SQL
# Prefix keys to preserve exact unsigned 64-bit IDs even in awk implementations using doubles.
awk 'FILENAME == ARGV[1] { known["g" $0]=1; next } !(("g" $0) in known)' "$work/guilds" "$work/lists" >"$work/missing"
if [ -s "$work/missing" ]; then
    echo "Blocked: $(wc -l <"$work/missing") playlist guild(s) missing from Identity. Reconcile before routing." >&2
    exit 1
fi
echo 'Every playlist guild exists in Identity.'
