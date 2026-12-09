#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
export PLAYLIST_ADMIN_PASSWORD="$(openssl rand -hex 24)"
export PLAYLIST_VERIFY_PASSWORD="$(openssl rand -hex 24)"
export PLAYLIST_PLAYBACK_KEY="$(openssl rand -base64 32)"
export OWNER_PASSWORD="$(openssl rand -hex 24)" WRITER_PASSWORD="$(openssl rand -hex 24)"
export IDENTITY_MOBILE_KEY="$(openssl rand -base64 32)" IDENTITY_PLAYLIST_KEY="$(openssl rand -base64 32)"
export PLAYLIST_QUEUED_KEY="$(openssl rand -base64 32)"
export APP_SIGNING_KEY="$(openssl rand -hex 32)" PLAYLIST_MOBILE_KEY="$(openssl rand -base64 32)"
project="playlist-rehearsal-${RANDOM}-$$"
compose=(docker compose -p "$project" -f compose.playlists-rehearsal.yaml -f compose.playlists-writes.yaml)
trap '"${compose[@]}" down -v --remove-orphans' EXIT
"${compose[@]}" up --build -d --wait playlist-db playlists
"${compose[@]}" exec -T -e PGUSER=postgres playlist-db sh /migration/fixture.sh
"${compose[@]}" run --rm --no-deps probe
"${compose[@]}" restart playlist-db playlists
"${compose[@]}" up -d --wait playlist-db playlists
"${compose[@]}" run --rm --no-deps probe

"${compose[@]}" stop playlists
"${compose[@]}" exec -T -e WRITER_PASSWORD="$WRITER_PASSWORD" playlist-db psql -X -v ON_ERROR_STOP=1 -U postgres -d playlist_db <<'SQL'
\getenv pw WRITER_PASSWORD
ALTER ROLE playlist_runtime PASSWORD :'pw';
ALTER TABLE playlist_tracks ADD CHECK (track_identifier <> 'reject');
SQL
"${compose[@]}" up --build -d --wait identity playlist-writer
probe() { "${compose[@]}" run --rm --no-deps writer-probe "$1"; }
probe write
"${compose[@]}" restart playlist-db playlist-writer
"${compose[@]}" up -d --wait playlist-db playlist-writer
probe replay
"${compose[@]}" run --build --rm --no-deps routing-probe
"${compose[@]}" stop identity
probe outage
"${compose[@]}" stop playlist-writer
"${compose[@]}" run --rm --no-deps routing-probe outage
