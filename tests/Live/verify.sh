#!/usr/bin/env bash
# Use a disposable deployment. Only the Discord application and its guild are external.
set -euo pipefail
cd "$(dirname "$0")/../.."
umask 077
mkdir -p TestResults
report=TestResults/live-e2e.txt
: > "$report"
record() { echo "$1" | tee -a "$report"; }
record "Starting nightly live checks"
: "${E2E_DISCORD_TOKEN:?Set the dedicated E2E bot token}"
: "${DISCORD_TEST_GUILD_ID:?Set the dedicated test guild ID}"
ids=$(python3 tests/Live/discord.py)
read -r application owner <<< "$ids"
[[ "$application" =~ ^[0-9]+$ && "$owner" =~ ^[0-9]+$ && "$DISCORD_TEST_GUILD_ID" =~ ^[0-9]+$ ]]
record "PASS Discord bot identity and isolated guild"

work=$(mktemp -d)
project="mm-live-$RANDOM-$$"
env_file="$work/.env"
stack=(docker compose --env-file "$env_file" -p "$project" -f docker-compose.yaml)
cleanup() {
    local status=$?
    if (( status != 0 )); then record "FAIL live stack check"; fi
    if [[ -s "$env_file" ]]; then
        "${stack[@]}" down -v --remove-orphans || status=1
    fi
    rm -rf "$work"
    exit "$status"
}
trap cleanup EXIT
mkdir -p "$work/deploy/local"
cp deploy/local/configure.py "$work/deploy/local/"
cp .env.example "$work/"
python3 "$work/deploy/local/configure.py"
export MS_DISCORD_TOKEN="$E2E_DISCORD_TOKEN" MS_DISCORD_OAUTH_CLIENT_ID="$application"
export MS_DISCORD_OAUTH_CLIENT_SECRET=unused-for-disposable-identity
unset E2E_DISCORD_TOKEN
"${stack[@]}" up -d --wait --wait-timeout 120 identity-db
identity() {
    "${stack[@]}" exec -T identity-db psql -XqAt -v ON_ERROR_STOP=1 -U postgres -d identity_db "$@"
}
# Seed only a mobile account. Playback must read Discord and establish membership through Identity.
identity -c "INSERT INTO mobile_app_users(discord_user_id,username) VALUES ($owner,'nightly');"
"${stack[@]}" up -d --build --wait --wait-timeout 420
"${stack[@]}" exec -T lavalink sh -ec '
    wget -qO- --header="Authorization: $LAVALINK_SERVER_PASSWORD" http://127.0.0.1:2333/v4/info' |
    python3 -c 'import json,sys; info=json.load(sys.stdin); print(info["version"]["semver"])'
record "PASS live Lavalink and service health"

membership="SELECT count(*) FROM user_guilds WHERE guild_id=$DISCORD_TEST_GUILD_ID AND discord_user_id=$owner"
for _ in {1..60}; do
    if [[ "$(identity -c "$membership")" == 1 ]]; then break; fi
    sleep 2
done
[[ "$(identity -c "$membership")" == 1 ]]
record "PASS Discord Gateway to Playback to Identity guild synchronization"
identity -c "UPDATE guild_data SET is_premium=true WHERE guild_id=$DISCORD_TEST_GUILD_ID;"
python3 tests/LocalStack/check.py "$env_file" "$("${stack[@]}" port mobile-gateway 8080)" live "$owner" "$DISCORD_TEST_GUILD_ID"
record "PASS gateway authorization, queue, favorites and playlist round trip"
