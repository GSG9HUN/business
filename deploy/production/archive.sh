#!/usr/bin/env bash
# Only tracked runtime inputs from a specific commit. No working tree secrets.
set -euo pipefail
cd "$(dirname "$0")/../.."
[[ ${1:-} =~ ^[0-9a-f]{40}$ && $(git rev-parse "$1^{commit}") == "$1" ]] || exit 2
git archive --format=tar "$1" -- .dockerignore global.json docker-compose.yaml src \
    deploy/production deploy/local deploy/migrations lavalink-server/application.yaml
