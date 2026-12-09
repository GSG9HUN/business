#!/bin/sh
# Disposable fixture only, after both writer hosts have stopped.
set -eu
scripts=$(cd "$(dirname "$0")" && pwd)
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
cd "$work"
umask 077
owner() { psql -X -v ON_ERROR_STOP=1 -d playlist_db "$@"; }
legacy() { psql -X -v ON_ERROR_STOP=1 -d legacy_fixture "$@"; }
reject() {
    reason=$1
    shift
    if "$@" >rejected.log 2>&1 || ! grep -q "$reason" rejected.log; then
        cat rejected.log >&2
        exit 1
    fi
}
# Reuse the exact input saved by the forward fixture, including its original checksums.
baseline=${PLAYLIST_FIXTURE_BASELINE:-/tmp/playlist-forward-fixture}
legacy <<'SQL'
INSERT INTO guild_data VALUES (123);
INSERT INTO bot_control_commands(command_id,guild_id,type,status) VALUES
    ('once',123,'addSong',2),('batch',456,'savePlaylist',2),('route-add',456,'addSong',2),
    ('late',456,'savePlaylist',3),('route-missing',456,'addSong',3);
SQL
reject 'Fence playlist_runtime' owner -f "$scripts/export-owner.sql"
owner <<'SQL'
ALTER ROLE playlist_runtime NOLOGIN;
DELETE FROM playlists WHERE id=7;
UPDATE playlists SET name='Renamed, ő' WHERE id=8;
ALTER SEQUENCE playlists_id_seq RESTART WITH 500;
ALTER SEQUENCE playlist_tracks_id_seq RESTART WITH 600;
SQL
mkdir reverse
cd reverse
sh "$scripts/bundle.sh" reverse playlist_db
cp -R "$baseline" baseline
cp playlists.csv unchanged
sed 's/Renamed/Changed/' unchanged > playlists.csv
reject 'checksum mismatch' sh "$scripts/bundle.sh" check legacy_fixture
mv unchanged playlists.csv
reject 'Wrong rollback target' legacy -v apply_to=wrong -f "$scripts/rollback.sql"
legacy -c "UPDATE playlists SET name='drift' WHERE id=8"
reject 'Legacy drift' legacy -f "$scripts/rollback.sql"
legacy -c "UPDATE playlists SET name='Mix, ő' WHERE id=8; UPDATE bot_control_commands SET status=1 WHERE command_id='batch'"
reject 'Drain pending' legacy -f "$scripts/rollback.sql"
reject 'Drain pending' legacy -f "$scripts/export.sql"
legacy -c "UPDATE bot_control_commands SET status=3 WHERE command_id='batch'"
reject 'inconsistent Playback' legacy -f "$scripts/rollback.sql"
legacy -c "UPDATE bot_control_commands SET status=2 WHERE command_id='batch'"
cp tracks.csv complete
head -1 complete > tracks.csv
reject 'Incomplete owner export' legacy -f "$scripts/rollback.sql"
mv complete tracks.csv
sh "$scripts/bundle.sh" check legacy_fixture
test "$(legacy -Atc 'SELECT count(*) FROM playlists')" = 2
test "$(legacy -Atc 'SELECT last_value FROM playlists_id_seq')" = 80
test "$(legacy -Atc 'SELECT count(playlist_saved_count) FROM bot_control_commands')" = 2
sh "$scripts/bundle.sh" apply legacy_fixture legacy_fixture
sh "$scripts/bundle.sh" apply legacy_fixture legacy_fixture
mkdir verified
(cd verified && legacy -f "$scripts/export.sql")
for file in playlists tracks snapshots commands; do
    diff "$file.csv" "verified/$file.csv" >/dev/null
done
test "$(legacy -Atc "SELECT nextval('playlists_id_seq'),nextval('playlist_tracks_id_seq')")" = '500|600'
test "$(legacy -Atc "SELECT status FROM bot_control_commands WHERE command_id='late'")" = 3
echo 'Fencing, drift rejection, dry run, reverse parity, replay and sequence preservation passed.'
