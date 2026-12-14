#!/usr/bin/env bash
# Called by receive.sh with the deployment lock held.
source "$(dirname "$0")/common.sh"
ops="$root/deploy/production"
[[ "$(dirname "$root")" == "$home/releases" ]] || exit 2
[[ "$(stat -c %a "$env_file")" == 600 ]] || { echo 'service.env must have mode 600.' >&2; exit 1; }
host=$("${stack[@]}" config --format json | python3 "$ops/check-config.py")
old_bot=$(docker ps --filter name='^/discord-bot$' --format '{{.ID}}')
if [[ -n "$old_bot" ]]; then
    echo 'Stop the previous Discord bot before deploying this stack.' >&2
    exit 1
fi

"${stack[@]}" pull --ignore-buildable
"${stack[@]}" build --pull
"${stack[@]}" run --rm --no-deps -T caddy caddy validate --config /etc/caddy/Caddyfile

previous=$(readlink -f "$home/current" || true)
existing=$("${stack[@]}" ps -aq identity-db playlist-db discovery-db playback-db)
if [[ -L "$home/current" || -n "$existing" ]]; then
    # Fail before touching running containers if any database cannot be backed up.
    bash "$ops/backup.sh"
fi
lock_operations
switch_link() {
    ln -s "$1" "$home/.$2.$$"
    mv -Tf "$home/.$2.$$" "$home/$2"
}
start_release() {
    bash "$1/deploy/production/compose.sh" up -d --wait --wait-timeout 420 --no-build --pull never &&
        curl --fail --silent --show-error --retry 12 --retry-all-errors --retry-delay 5 \
            --max-time 10 --resolve "$host:443:127.0.0.1" "https://$host/health/ready" >/dev/null
}
if ! start_release "$root"; then
    echo 'Release failed health checks.' >&2
    if [[ -L "$home/current" && -f "$previous/deploy/production/compose.sh" ]]; then
        echo 'Attempting previous application release without modifying database contents.' >&2
        start_release "$previous" || echo 'Rollback failed. Operator intervention required.' >&2
    fi
    exit 1
fi
if [[ -L "$home/current" ]]; then switch_link "$previous" previous; fi
switch_link "$root" current
echo "Ready: $root"
