#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../../deploy"
export PLAYLIST_ADMIN_PASSWORD="$(openssl rand -hex 24)"
export PLAYLIST_PLAYBACK_KEY="$(openssl rand -base64 32)"
export OWNER_PASSWORD="$(openssl rand -hex 24)" WRITER_PASSWORD="$(openssl rand -hex 24)"
export IDENTITY_MOBILE_KEY="$(openssl rand -base64 32)" IDENTITY_PLAYLIST_KEY="$(openssl rand -base64 32)"
export PLAYLIST_QUEUED_KEY="$(openssl rand -base64 32)"
export APP_SIGNING_KEY="$(openssl rand -hex 32)" PLAYLIST_MOBILE_KEY="$(openssl rand -base64 32)"
project="playlist-rehearsal-${RANDOM}-$$"
compose=(docker compose -p "$project" -f compose.playlists-rehearsal.yaml)
trap '"${compose[@]}" down -v --remove-orphans' EXIT
"${compose[@]}" up -d --wait identity-db playlist-db
"${compose[@]}" exec -T identity-db psql -X -v ON_ERROR_STOP=1 -U postgres -d identity_db <<'SQL'
INSERT INTO guild_data (guild_id,is_premium,premium_until_utc)
VALUES (123,false,NULL),(456,true,NULL),(789,true,now()-interval '1 minute');
INSERT INTO mobile_app_users (discord_user_id,username) VALUES (42,'member');
INSERT INTO user_guilds (discord_user_id,guild_id,name,permissions)
SELECT 42,guild_id,'fixture',0 FROM guild_data;
SQL
"${compose[@]}" exec -T playlist-db psql -X -v ON_ERROR_STOP=1 -U postgres -d playlist_db <<'SQL'
INSERT INTO playlists(id,guild_id,name) VALUES (8,456,'Mix, ő');
SELECT setval('playlists_id_seq',80), setval('playlist_tracks_id_seq',90);
ALTER TABLE playlist_tracks ADD CHECK (track_identifier <> 'reject');
SQL
"${compose[@]}" up --build -d --wait identity playlist-writer
probe() { "${compose[@]}" run --rm --no-deps writer-probe "$1"; }
# A staging configuration copied to Production must fail before binding a port.
if output=$(timeout 30s "${compose[@]}" run --rm --no-deps -e ASPNETCORE_ENVIRONMENT=Production playlist-writer 2>&1); then
    echo 'Staging writes unexpectedly started outside Staging' >&2
    exit 1
fi
grep -q 'Staging writes require the Staging environment' <<<"$output"
probe write
db() { "${compose[@]}" exec -T playlist-db psql -X -v ON_ERROR_STOP=1 -U postgres -d playlist_db -c "$1"; }
db 'REVOKE INSERT ON playlist_closed_commands FROM playlist_runtime'
probe missing-grant
db 'GRANT INSERT ON playlist_closed_commands TO playlist_runtime'
"${compose[@]}" restart playlist-db playlist-writer
"${compose[@]}" up -d --wait playlist-db playlist-writer
probe replay
"${compose[@]}" run --build --rm --no-deps routing-probe
"${compose[@]}" stop identity
probe outage
"${compose[@]}" stop playlist-writer
"${compose[@]}" run --rm --no-deps routing-probe outage
