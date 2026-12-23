#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../../deploy"
export DISCOVERY_RUNTIME_PASSWORD="$(openssl rand -hex 24)" DISCOVERY_ADMIN_PASSWORD="$(openssl rand -hex 24)"
export DISCOVERY_REST_KEY="$(openssl rand -hex 32)"
export DISCOVERY_MOBILE_KEY="$(openssl rand -base64 32)" DISCOVERY_PLAYBACK_KEY="$(openssl rand -base64 32)"
export FIXTURE_MOBILE_KEY="$(openssl rand -base64 48)" FIXTURE_IDENTITY_KEY="$(openssl rand -base64 32)"
export FIXTURE_PLAYBACK_KEY="$(openssl rand -base64 32)" FIXTURE_PLAYLISTS_KEY="$(openssl rand -base64 32)"
compose=(docker compose -p "discovery-rehearsal-${RANDOM}-$$" -f compose.discovery-rehearsal.yaml --profile verify)
trap '"${compose[@]}" down -v --remove-orphans' EXIT

db() { "${compose[@]}" exec -T -e PGUSER=postgres discovery-db "$@"; }
probe() { "${compose[@]}" run --rm --no-deps discovery-probe "$1"; }
reject_startup() {
    local output
    if output=$(timeout 30s "${compose[@]}" run --rm --no-deps -e "$1" discovery 2>&1); then
        echo 'Invalid Discovery configuration unexpectedly started' >&2
        exit 1
    fi
    grep -q "$2" <<<"$output"
}

"${compose[@]}" build discovery discovery-probe mobile-gateway
"${compose[@]}" up -d --wait discovery-db provider
reject_startup DiscoveryProvider__TimeoutSeconds=0 'Discovery requires isolated'
reject_startup LAVALINK_PASSWORD=voice-fixture 'Discovery requires isolated'
db psql -X -v ON_ERROR_STOP=1 -d discovery_db <<'SQL'
INSERT INTO favorite_track VALUES
    (7,42,upper(encode(sha256('youtube:preserved'::bytea),'hex')),'original',E'Mix, "ő"\nline','artist','2025-01-02T03:04:05.123456Z'),
    (8,43,repeat('A',64),'second','untouched','author',now());
ALTER SEQUENCE favorite_track_id_seq RESTART WITH 40;
INSERT INTO user_music_settings VALUES (42,true),(18446744073709551615,false);
SQL
if db psql -X -U discovery_runtime -d discovery_db -c 'UPDATE favorite_track SET user_id = 1'; then
    echo "Runtime unexpectedly changed favorite ownership" >&2
    exit 1
fi
"${compose[@]}" up -d --wait mobile-gateway
probe write

db psql -X -v ON_ERROR_STOP=1 -d discovery_db -c 'REVOKE DELETE ON favorite_track FROM discovery_runtime'
probe unready
db psql -X -v ON_ERROR_STOP=1 -d discovery_db -c 'GRANT DELETE ON favorite_track TO discovery_runtime'
"${compose[@]}" restart discovery-db discovery
"${compose[@]}" up -d --wait discovery-db discovery
probe restart
"${compose[@]}" stop provider
probe outage
db psql -X -v ON_ERROR_STOP=1 -d discovery_db -c '
    INSERT INTO discovery_schema_migrations(version)
    SELECT MAX(version) + 1
    FROM discovery_schema_migrations
'
probe unready
