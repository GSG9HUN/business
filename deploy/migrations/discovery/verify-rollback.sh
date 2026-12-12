#!/bin/sh
set -eu
scripts=$(cd "$(dirname "$0")" && pwd)
cd "$1"
transfer() { sh "$scripts/transfer.sh" "$@"; }
legacy() { psql -qXAt -v ON_ERROR_STOP=1 -d discovery_legacy_fixture -c "$1"; }
original=$(cat baseline.hash)
if transfer import discovery_db original "$original"; then exit 1; fi
psql -X -v ON_ERROR_STOP=1 -d discovery_db -f "$scripts/freeze.sql"
if psql -X -U discovery_runtime -d discovery_db -c 'DELETE FROM favorite_track'; then exit 1; fi
reverse=$(transfer reverse discovery_db owner)
rollback() { transfer rollback discovery_legacy_fixture owner "$reverse" original "$original" "$@"; }
legacy "UPDATE favorite_track SET title='drift' WHERE id=8"
if rollback; then exit 1; fi
legacy "UPDATE favorite_track SET title='untouched' WHERE id=8"
rollback
test "$(legacy 'SELECT count(*) FROM favorite_track WHERE id=7')" = 1
test "$(legacy 'SELECT last_value FROM favorite_track_id_seq')" = 40
test "$(legacy 'SELECT is_called FROM favorite_track_id_seq')" = f
rollback --commit
rollback --commit
test "$(legacy 'SELECT count(*) FROM favorite_track WHERE id=7')" = 0
test "$(legacy 'SELECT count(*) FROM favorite_track WHERE id=40 AND user_id=42')" = 1
test "$(legacy 'SELECT search_picker_enabled FROM user_music_settings WHERE user_id=42')" = f
test "$(legacy 'SELECT autoplay_enabled FROM guild_music_settings WHERE guild_id=123')" = t
test "$(legacy "SELECT nextval('favorite_track_id_seq')")" -gt 40
echo 'Rollback, dry run, replay and unchanged Playback guild setting verified'
