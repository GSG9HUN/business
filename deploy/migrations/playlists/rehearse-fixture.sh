#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
export PLAYLIST_ADMIN_PASSWORD="$(openssl rand -hex 24)"
export PLAYLIST_VERIFY_PASSWORD="$(openssl rand -hex 24)"
export PLAYLIST_PLAYBACK_KEY="$(openssl rand -base64 32)"
project="playlist-rehearsal-${RANDOM}-$$"
compose=(docker compose -p "$project" -f compose.playlists-rehearsal.yaml)
trap '"${compose[@]}" down -v --remove-orphans' EXIT
"${compose[@]}" up --build -d --wait playlist-db playlists
"${compose[@]}" exec -T -e PGUSER=postgres playlist-db sh /migration/fixture.sh
"${compose[@]}" run --rm --no-deps probe
"${compose[@]}" restart playlist-db playlists
"${compose[@]}" up -d --wait playlist-db playlists
"${compose[@]}" run --rm --no-deps probe
