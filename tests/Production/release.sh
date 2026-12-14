#!/usr/bin/env bash
# Run the actual archive, SSH receiver and release manager without contacting a server.
set -euo pipefail
cd "$(dirname "$0")/../.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
export MM_HOME="$work/host"
mkdir -p "$MM_HOME" "$work/bin"
revision=$(git rev-parse HEAD)
ops=deploy/production
generate=(python3 deploy/local/configure.py --output "$MM_HOME/service.env")
if "${generate[@]}" --production-host https://bad.example.org; then exit 1; fi
"${generate[@]}" --production-host api.example.org
test "$(stat -c %a "$MM_HOME/service.env")" = 600
if "${generate[@]}" --production-host other.example.org; then exit 1; fi
grep -qx 'MS_DISCORD_OAUTH_REDIRECT_URI=https://api.example.org/api/auth/discord/callback' "$MM_HOME/service.env"
bash "$ops/archive.sh" "$revision" > "$work/package.tar"
tar -tf "$work/package.tar" > "$work/list"
if grep -E '(^|/)(service\.env|\.env|MobileApp|tests)(/|$)' "$work/list"; then exit 1; fi

cat > "$work/bin/docker" <<'STUB'
#!/usr/bin/env bash
set -eu
case " $* " in
    *" config --format json "*)
        echo '{"services":{"caddy":{"ports":[{"published":"80"},{"published":"443"}],"environment":{"MS_PUBLIC_HOST":"api.example.org"},"restart":"unless-stopped","cpus":1,"mem_limit":512,"logging":{"driver":"json-file","options":{"max-size":"10m","max-file":"5"}}},"identity":{"environment":{"DiscordOAuth__RedirectUri":"https://api.example.org/api/auth/discord/callback"},"restart":"unless-stopped","cpus":1,"mem_limit":512,"logging":{"driver":"json-file","options":{"max-size":"10m","max-file":"5"}}}}}' ;;
    *" pg_dump "*) [[ -z "${FAIL_DUMP:-}" ]] && echo "probe" || exit 1 ;;
    *" pg_restore "*) grep -qx probe ;;
    *" up -d "*) echo "$MS_RELEASE" >> "$MM_HOME/starts" ;;
    *" ps "*|*" pull "*|*" build "*|*" run "*) ;;
    *) exit 2 ;;
esac
STUB
cat > "$work/bin/curl" <<'STUB'
#!/usr/bin/env bash
set -eu
running=$(tail -1 "$MM_HOME/starts")
[[ -z "${FAIL_NEW:-}" || "$(basename "$(readlink "$MM_HOME/current")")" == "$running" ]]
echo "$running" >> "$MM_HOME/healthy"
STUB
chmod +x "$work/bin/"*
export PATH="$work/bin:$PATH"
receive() { SSH_ORIGINAL_COMMAND="deploy $revision" bash "$ops/receive.sh" < "$work/package.tar"; }
if SSH_ORIGINAL_COMMAND='deploy main' bash "$ops/receive.sh" < "$work/package.tar"; then exit 1; fi
receive
first=$(readlink "$MM_HOME/current")
test -r "$first/docker-compose.yaml"
test "$(stat -c %a "$first/deploy/local/init.sh")" = 644
if FAIL_DUMP=1 receive; then exit 1; fi
test "$(wc -l < "$MM_HOME/starts")" = 1
if FAIL_NEW=1 receive; then exit 1; fi
test "$(readlink "$MM_HOME/current")" = "$first"
test "$(wc -l < "$MM_HOME/starts")" = 3
test "$(wc -l < "$MM_HOME/healthy")" = 2
test "$(tail -1 "$MM_HOME/starts")" = "$(basename "$first")"
receive
test "$(readlink "$MM_HOME/previous")" = "$first"
test "$(readlink "$MM_HOME/current")" != "$first"
echo 'Verified release promotion, backup failure and application rollback.'
