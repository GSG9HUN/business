#!/usr/bin/env bash
# Only a unique disposable project is created and removed. Never use local bot credentials.
set -euo pipefail
cd "$(dirname "$0")/../.."
work=$(mktemp -d)
project="mm-check-$RANDOM-$$"
env_file="$work/.env"
mkdir -p "$work/deploy/local"
cp deploy/local/configure.py "$work/deploy/local/"
cp .env.example "$work/"
python3 "$work/deploy/local/configure.py"
if python3 "$work/deploy/local/configure.py"; then exit 1; fi
sed -i -e 's/^MS_DISCORD_TOKEN=.*/MS_DISCORD_TOKEN=test-only/' \
    -e 's/^MS_DISCORD_OAUTH_CLIENT_ID=.*/MS_DISCORD_OAUTH_CLIENT_ID=123/' \
    -e 's/^MS_DISCORD_OAUTH_CLIENT_SECRET=.*/MS_DISCORD_OAUTH_CLIENT_SECRET=fixture/' \
    -e 's|^MS_DISCORD_OAUTH_ANDROID_REDIRECT_URI=.*|MS_DISCORD_OAUTH_ANDROID_REDIRECT_URI=mobile://login|' "$env_file"

stack=(docker compose --env-file "$env_file" -p "$project" -f docker-compose.yaml -f tests/LocalStack/compose.ci.yaml)
cleanup() {
    if [ "$?" != 0 ]; then
        "${stack[@]}" ps -a || true
        "${stack[@]}" logs --tail 30 || true
    fi
    "${stack[@]}" down -v --remove-orphans
    rm -rf "$work"
}
trap cleanup EXIT
# Check default file and environment discovery without loading developer credentials.
cp docker-compose.yaml "$work/"
# The CI overlay replaces the gateway port. Check the real mapping without starting it.
unset MS_GATEWAY_HOST MS_GATEWAY_PORT
check_gateway_port() {
    (cd "$work" && docker compose config --format json) | python3 -c '
import json, sys
services = json.load(sys.stdin)["services"]
assert [name for name, service in services.items() if service.get("ports")] == ["mobile-gateway"]
port, = services["mobile-gateway"]["ports"]
assert port["host_ip"] == sys.argv[1]
assert int(port["published"]) == int(sys.argv[2]) and port["target"] == 8080
' "$@"
}
check_gateway_port 127.0.0.1 5281
sed -i '/^MS_GATEWAY_HOST=/d' "$env_file"
check_gateway_port 127.0.0.1 5281
MS_GATEWAY_HOST= MS_GATEWAY_PORT= check_gateway_port 127.0.0.1 5281
MS_GATEWAY_HOST=0.0.0.0 check_gateway_port 0.0.0.0 5281
MS_GATEWAY_HOST=192.0.2.10 MS_GATEWAY_PORT=6200 check_gateway_port 192.0.2.10 6200

# Exercise older environment files and custom values without logging resolved secrets.
unset MS_APP_AUTH_ISSUER MS_APP_AUTH_AUDIENCE MS_MUSIC_JOIN_DEADLINE MS_MUSIC_LEAVE_DEADLINE
check_settings() {
    "${stack[@]}" config --format json | python3 -c '
import json, sys
services = json.load(sys.stdin)["services"]
identity = services["identity"]["environment"]
gateway = services["mobile-gateway"]["environment"]
playback = services["playback"]["environment"]
issuer, audience, join, leave = sys.argv[1:]
assert identity["AppAuth__Issuer"] == gateway["APP_AUTH_ISSUER"] == issuer
assert identity["AppAuth__Audience"] == gateway["APP_AUTH_AUDIENCE"] == audience
assert playback["MUSIC_JOIN_DEADLINE"] == join
assert playback["MUSIC_LEAVE_DEADLINE"] == leave
' "$@"
}
sed -i -E '/^MS_(APP_AUTH_(ISSUER|AUDIENCE)|MUSIC_(JOIN|LEAVE)_DEADLINE)=/d' "$env_file"
check_settings melodias-local mobile 00:00:30 00:00:15
cat >> "$env_file" <<'ENV'
MS_APP_AUTH_ISSUER=local-test
MS_APP_AUTH_AUDIENCE=test-client
MS_MUSIC_JOIN_DEADLINE=00:00:42
MS_MUSIC_LEAVE_DEADLINE=00:00:23
ENV
check_settings local-test test-client 00:00:42 00:00:23

databases=(identity-db playlist-db discovery-db playback-db)
"${stack[@]}" up -d --wait --wait-timeout 120 "${databases[@]}"
for db in "${databases[@]}"; do
    "${stack[@]}" exec -T "$db" bash -s -- baseline < tests/LocalStack/restore.sh > "$work/$db.initial"
done
"${stack[@]}" up -d --build --wait --wait-timeout 240
"${stack[@]}" exec -T identity-db psql -X -v ON_ERROR_STOP=1 -U postgres -d identity_db <<'SQL'
INSERT INTO guild_data(guild_id,is_premium) VALUES(123,true);
INSERT INTO mobile_app_users(discord_user_id,username) VALUES(42,'member');
INSERT INTO user_guilds(discord_user_id,guild_id,name,permissions) VALUES(42,123,'local',0);
SQL

"${stack[@]}" exec -T playback-db psql -X -v ON_ERROR_STOP=1 -U postgres -d playback_db <<'SQL'
INSERT INTO bot_control_commands(command_id,guild_id,type,user_id,status,created_at_utc,completed_at_utc,result_json)
VALUES ('history',123,'pause',42,2,now(),now(),'{}'), ('foreign',123,'pause',43,2,now(),now(),'{}');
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
"${stack[@]}" exec -T playlist-db psql -X -v ON_ERROR_STOP=1 -U postgres -d playlist_db < tests/LocalStack/playlist-realtime.sql
 

"${stack[@]}" stop mobile-gateway playback discovery playlists identity
playback_id=$("${stack[@]}" ps -aq playback)
test "$(docker inspect --format '{{.State.ExitCode}}' "$playback_id")" = 0
failures=0
for db in "${databases[@]}"; do
    if "${stack[@]}" exec -T "$db" bash -s -- restore < tests/LocalStack/restore.sh > "$work/$db.final" &&
        diff -u "$work/$db.initial" "$work/$db.final"; then
        echo "Verified $db migration history, schema, restored rows and sequences"
    else
        echo "Restore check failed for $db" >&2
        failures=$((failures + 1))
    fi
done
test "$failures" = 0
