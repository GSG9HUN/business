# Shared by the production CLI scripts. Keep credentials outside the checkout.
set -euo pipefail
umask 077
root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd -P)
home=${MM_HOME:-/opt/melodias}
env_file="$home/service.env"
project=${MM_PROJECT:-melodias-microservices}
[[ "$home" = /* && "$home" != / && -r "$env_file" ]] || {
    echo 'Expected a private service.env in an absolute MM_HOME directory.' >&2
    exit 1
}
stack=(docker compose --project-name "$project" --env-file "$env_file"
    -f "$root/docker-compose.yaml" -f "$root/deploy/production/compose.yaml")
databases=(identity playlist discovery playback)

lock_operations() {
    exec 9>"$home/operations.lock"
    flock -w 900 9 || { echo 'Another maintenance operation is still running.' >&2; exit 1; }
}

# Use immutable, release-specific local image tags for the five application builds.
if [[ "$(basename "$root")" =~ ^[0-9a-f]{40}-[a-zA-Z0-9]{8}$ ]]; then
    export MS_RELEASE="$(basename "$root")"
fi
