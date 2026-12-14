#!/usr/bin/env bash
# Install as a forced SSH command. Only a trusted release key may send a tar stream.
set -euo pipefail
umask 077
home=${MM_HOME:-/opt/melodias}
[[ ${SSH_ORIGINAL_COMMAND:-} =~ ^deploy\ ([0-9a-f]{40})$ ]] || exit 2
revision=${BASH_REMATCH[1]}
[[ "$home" = /* && "$home" != / && -r "$home/service.env" ]]
mkdir -p "$home/releases"
exec 8>"$home/deploy.lock"
flock -n 8 || { echo 'A deployment is already running.' >&2; exit 1; }
incoming=$(mktemp -d "$home/releases/.incoming.XXXXXXXX")
trap 'rm -rf -- "$incoming"' EXIT
(umask 022; tar --extract --file=- --no-same-owner --no-same-permissions --directory="$incoming")
test -f "$incoming/deploy/production/activate.sh"
# A rerun gets a distinct path. Never overwrite files mounted by live containers.
release="$home/releases/$revision-${incoming##*.}"
mv -T "$incoming" "$release"
trap - EXIT
echo "Preparing $release"
bash "$release/deploy/production/activate.sh"
