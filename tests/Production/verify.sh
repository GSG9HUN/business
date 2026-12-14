#!/usr/bin/env bash
# All data, keys and certificates belong to this isolated Compose project.
set -euo pipefail
cd "$(dirname "$0")/../.."
work=$(mktemp -d)
export MM_HOME="$work" MM_PROJECT="mm-ops-${RANDOM}-$$"
ops=deploy/production
mkdir -p "$work/deploy/local"
cp deploy/local/configure.py "$work/deploy/local/"
cp .env.example "$work/"
python3 "$work/deploy/local/configure.py"
mv "$work/.env" "$work/service.env"
sed -i -e 's/^MS_DISCORD_TOKEN=.*/MS_DISCORD_TOKEN=test-only/' \
    -e 's/^MS_DISCORD_OAUTH_CLIENT_ID=.*/MS_DISCORD_OAUTH_CLIENT_ID=123/' \
    -e 's/^MS_DISCORD_OAUTH_CLIENT_SECRET=.*/MS_DISCORD_OAUTH_CLIENT_SECRET=fixture/' \
    -e 's|^MS_DISCORD_OAUTH_REDIRECT_URI=.*|MS_DISCORD_OAUTH_REDIRECT_URI=https://api.example.org/api/auth/discord/callback|' "$work/service.env"
echo 'MS_PUBLIC_HOST=api.example.org' >> "$work/service.env"
stack=(docker compose -p "$MM_PROJECT" --env-file "$work/service.env" -f docker-compose.yaml
    -f tests/LocalStack/compose.ci.yaml -f "$ops/compose.yaml" -f tests/Production/compose.ci.yaml)
cleanup() {
    "${stack[@]}" down -v --remove-orphans || true
    rm -rf "$work"
}
trap cleanup EXIT

bash "$ops/compose.sh" config --format json | python3 "$ops/check-config.py"
if MS_PUBLIC_HOST=other.example.org bash "$ops/compose.sh" config --format json | python3 "$ops/check-config.py"; then
    echo "Unexpected callback accepted" >&2
    exit 1
fi
"${stack[@]}" up -d --wait --wait-timeout 300 --build
"${stack[@]}" exec -T caddy caddy validate --config /etc/caddy/Caddyfile
port=$("${stack[@]}" port caddy 443)
"${stack[@]}" cp caddy:/data/caddy/pki/authorities/local/root.crt "$work/root.crt"
https=(curl -4 --cacert "$work/root.crt" -sS --max-time 10)
origin="https://localhost:${port##*:}"
"${https[@]}" --retry 6 --retry-all-errors --retry-delay 2 -f "$origin/health/ready"
status() { "${https[@]}" -o /dev/null -w '%{http_code}' "$@"; }
test "$(status "$origin/api/guilds")" = 401
test "$(status -X POST "$origin/hubs/mobile/negotiate?negotiateVersion=1")" = 401
test "$(status "$origin/internal/v1/playback/events?guildId=1")" = 404

identity() { "${stack[@]}" exec -T identity-db psql -XAt -U postgres -d identity_db -v ON_ERROR_STOP=1 -c "$1"; }
premium() { bash "$ops/premium.sh" "$@"; }
identity 'INSERT INTO guild_data(guild_id) VALUES (123)'
for invalid in "grant 999 42 permanent" "grant 123 42 2000-01-01T00:00:00Z" "grant 123 42 bad" "revoke -1 42"; do
    read -ra args <<< "$invalid"
    if premium "${args[@]}"; then exit 1; fi
done
premium grant 123 42 2099-12-01T00:00:00Z
test "$(identity 'SELECT is_premium AND premium_until_utc > now() FROM guild_data WHERE guild_id=123')" = t
premium grant 123 42 permanent
test "$(identity 'SELECT is_premium AND premium_until_utc IS NULL FROM guild_data WHERE guild_id=123')" = t
premium status 123
premium revoke 123 42
test "$(identity 'SELECT is_premium FROM guild_data WHERE guild_id=123')" = f
test "$(identity 'SELECT count(*) FROM guild_premium_audit WHERE guild_id=123 AND changed_by_user_id=42')" = 3
premium history 123

bash "$ops/backup.sh"
setdir=$(find "$work/backups" -mindepth 1 -maxdepth 1 -type d -printf '%f\n')
bash "$ops/verify-backup.sh" "$setdir"
printf 'corrupt' >> "$work/backups/$setdir/identity_db.dump"
if bash "$ops/verify-backup.sh" "$setdir"; then exit 1; fi
test "$(identity 'SELECT count(*) FROM guild_premium_audit')" = 3
