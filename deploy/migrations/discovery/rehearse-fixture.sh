#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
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
reject_startup ASPNETCORE_ENVIRONMENT=Production 'Discovery staging writes require'
reject_startup LAVALINK_PASSWORD=voice-fixture 'Staging requires isolated'
db sh /migration/fixture.sh /tmp/discovery-transfer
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
"${compose[@]}" stop discovery
db sh /migration/verify-rollback.sh /tmp/discovery-transfer
"${compose[@]}" start discovery
probe unready
