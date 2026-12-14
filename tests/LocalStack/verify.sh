#!/usr/bin/env bash
# Only a unique disposable project is created and removed. Never use local bot credentials.
set -euo pipefail
cd "$(dirname "$0")/../.."
work=$(mktemp -d)
project="mm-check-$RANDOM-$$"
env_file="$work/.env.microservices"
mkdir -p "$work/deploy/local"
cp deploy/local/configure.py "$work/deploy/local/"
cp .env.microservices.example "$work/"
python3 "$work/deploy/local/configure.py"
if python3 "$work/deploy/local/configure.py"; then exit 1; fi
sed -i -e 's/^MS_DISCORD_TOKEN=.*/MS_DISCORD_TOKEN=test-only/' \
    -e 's/^MS_DISCORD_OAUTH_CLIENT_ID=.*/MS_DISCORD_OAUTH_CLIENT_ID=123/' \
    -e 's/^MS_DISCORD_OAUTH_CLIENT_SECRET=.*/MS_DISCORD_OAUTH_CLIENT_SECRET=fixture/' \
    -e 's|^MS_DISCORD_OAUTH_ANDROID_REDIRECT_URI=.*|MS_DISCORD_OAUTH_ANDROID_REDIRECT_URI=mobile://login|' "$env_file"

base=(docker compose --env-file "$env_file" -p "$project" -f docker-compose.microservices.yaml)
stack=("${base[@]}" -f tests/LocalStack/compose.ci.yaml)
cleanup() {
    if [ "$?" != 0 ]; then
        "${stack[@]}" ps -a || true
        "${stack[@]}" logs --tail 30 || true
    fi
    "${stack[@]}" down -v --remove-orphans
    rm -rf "$work"
}
trap cleanup EXIT
"${base[@]}" config --quiet
"${base[@]}" -f deploy/local/import.yaml config --quiet
"${stack[@]}" up -d --build --wait --wait-timeout 240
"${stack[@]}" exec -T identity-db psql -X -v ON_ERROR_STOP=1 -U postgres -d identity_db <<'SQL'
INSERT INTO guild_data(guild_id,is_premium) VALUES(123,true);
INSERT INTO mobile_app_users(discord_user_id,username) VALUES(42,'member');
INSERT INTO user_guilds(discord_user_id,guild_id,name,permissions) VALUES(42,123,'local',0);
SQL

check() {
    python3 tests/LocalStack/check.py "$env_file" "$("${stack[@]}" port mobile-gateway 8080)" "$1"
}
check create
"${stack[@]}" exec -T discovery-rest sh -ec '
    if wget -qO- http://127.0.0.1:8080/v4/info; then exit 1; fi
    if wget -qO- --header="Authorization: $DISCOVERY_KEY" http://127.0.0.1:8080/v4/sessions; then exit 1; fi
    wget -qO- --header="Authorization: $DISCOVERY_KEY" http://127.0.0.1:8080/v4/info >/dev/null'
"${stack[@]}" down
"${stack[@]}" up -d --wait --wait-timeout 240
check restart
