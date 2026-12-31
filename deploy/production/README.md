# Production on one Linux host

Use this guide for the [production overlay](compose.yaml). Running the root Compose file alone starts the [local stack](../local/README.md). Production adds Caddy, removes the gateway's host port and publishes only TCP 80 and 443. Caddy manages certificates and forwards REST and SignalR, including WebSocket upgrades. Its certificate storage survives releases.

## 1. Prepare the host

Use a dedicated Linux host with Docker Engine, Docker Compose v2.24.4 or newer, systemd, Bash, GNU coreutils, tar, Git, Python 3, curl, OpenSSH and flock. The containers build with the .NET 10 SDK. A host SDK is optional.

- Point a public DNS name at the host. Check both A and any AAAA records. Allow incoming TCP 80 and 443 for Caddy and restrict SSH to trusted deployment access. Leave 5281, PostgreSQL and Lavalink private.
- Use a dedicated `melodias` account with Docker access. Treat that access and the deployment key as host-administrator privileges. As a host administrator, prepare its private directory.

```sh
sudo install -d -o melodias -g melodias -m 0700 /opt/melodias
```

Run the remaining non-sudo commands as `melodias` from a trusted checkout outside `/opt/melodias`. The project name is `melodias-microservices`. Do not start a local stack on the same host with the same project name.

## 2. Configure credentials once

For a fresh deployment replace `api.example.org` with your DNS name.

```sh
python3 deploy/local/configure.py --production-host api.example.org --output /opt/melodias/service.env
```

The generator sets mode 0600, creates distinct keys and computes the callback. It refuses to overwrite an existing file. Edit the file privately. Keep an encrypted copy outside the host. Avoid printing the resolved Compose environment in a terminal log.

| Setting | Operation |
| --- | --- |
| `MS_DISCORD_TOKEN` | Bot token. The code requests all Discord intents. Enable the required privileged intents for this application. |
| `MS_DISCORD_OAUTH_CLIENT_ID` and `MS_DISCORD_OAUTH_CLIENT_SECRET` | Use the Discord OAuth application credentials. |
| `MS_PUBLIC_HOST` and `MS_DISCORD_OAUTH_REDIRECT_URI` | Register the exact generated `https://api.example.org/api/auth/discord/callback` in Discord. Keep the hostname and callback in sync. |
| `MS_DISCORD_OAUTH_ANDROID_REDIRECT_URI` | Keep `myapp://auth` for the current Android manifest. |
| `MS_BOT_PREFIX` and provider keys | Carry over the desired prefix and optional music provider credentials using the names in the [template](../../.env.example). |
| `MS_APP_AUTH_ISSUER`, `MS_APP_AUTH_AUDIENCE`, `MS_MUSIC_JOIN_DEADLINE`, `MS_MUSIC_LEAVE_DEADLINE` | Optional [token claims and voice timeouts](../local/README.md#optional-authentication-and-voice-settings). Existing files retain the same defaults. |

For an **existing five-service installation**, preserve the original project name, volumes, passwords and signing keys. Copy its environment to `/opt/melodias/service.env` with mode 0600, add the public hostname and update the callback. Check the [one-time setup metadata upgrade](../local/README.md#existing-service-volumes-from-pr-142) before starting new images. Never regenerate credentials for existing volumes.

For an **older shared database**, keep the old configuration and backup separately. The four new stores start empty. There is no data import. Users sign in again and premium access must be granted in Identity. Stop the old stack from its original directory with `docker compose down`, preserving volumes, before running a new process with the same bot token.

For Android, point [AppConstants.URLs.BaseUrl](../../MobileApp/core/common/src/commonMain/kotlin/com/dc/melodiasmario/core/common/AppConstants.kt) at `https://api.example.org/api` in the mobile release. The client derives `/hubs/mobile` from this address. An existing app built with the LAN address will not discover the production host automatically.

## 3. First release

Use the approved commit from `main` after the production changes have landed there. The archive contains only tracked deployment inputs. The following runs the same receiver as GitHub Actions on the server itself.

```bash
set -euo pipefail
git fetch origin main
revision=$(git rev-parse FETCH_HEAD)
bash deploy/production/compose.sh config --format json | python3 deploy/production/check-config.py
bash deploy/production/archive.sh "$revision" |
  SSH_ORIGINAL_COMMAND="deploy $revision" bash deploy/production/receive.sh
cd /opt/melodias/current
bash deploy/production/compose.sh ps
curl -fsS https://api.example.org/health/ready
```

Also check from an external client, then use the [live checklist](../../docs/testing/LiveE2E.md) with the public HTTPS address. Skip the local port forwarding instructions. The release probe uses the public certificate and resolves the hostname locally. It cannot verify external routing, Discord playback or a physical device.

## 4. Enable and verify backups

Install the timer from a reviewed checkout with administrator privileges. The daily job runs at 03:15 UTC. A missed run is caught up when the timer is activated.

```sh
sudo install -m 0644 deploy/production/melodias-backup.{service,timer} /etc/systemd/system/
sudo systemctl daemon-reload
sudo systemctl enable --now melodias-backup.timer
sudo systemctl start melodias-backup.service
sudo journalctl -u melodias-backup.service -n 25
```

[backup.sh](backup.sh) also runs before updates to an existing stack. It creates private PostgreSQL custom archives under `/opt/melodias/backups`, checks readability and writes SHA-256 checksums. Only complete sets appear under timestamped names. After success it rotates sets at least 14 days old. Each database has an independent transaction snapshot. Pause application writes for a coordinated recovery point.

Use a trusted backup name printed by the job. The verifier checks the checksums, restores each archive to a separate temporary database, checks schema history and removes the scratch database. Allow free space for the largest restore. Run this periodically and before relying on a backup.

```sh
cd /opt/melodias/current
bash deploy/production/backup.sh
bash deploy/production/verify-backup.sh BACKUP_DIRECTORY_NAME
```

Backups contain private application data. Monitor the timer, disk and failed units. Arrange encrypted off-host copies of completed sets and keep the original credentials separately. Host-local backups alone cannot recover a lost disk. For disaster recovery, use fresh isolated PostgreSQL 16 instances, recreate the original runtime roles and database access grants, then restore each archive into its corresponding empty database with `pg_restore --exit-on-error --single-transaction`. Check the [expected schemas](../../docs/architecture/DataOwnership.md) and permissions before switching traffic. The scripts never restore over a live store.

## 5. Manage premium access

Run the [operator CLI](premium.sh) on the host. Wait until the bot has observed the guild. Use the actual Discord guild ID and the responsible operator's numeric Discord ID. The operator ID is an audit attribution supplied by the administrator. OS access controls who can run the command.

```sh
cd /opt/melodias/current
bash deploy/production/premium.sh status GUILD_ID
bash deploy/production/premium.sh grant GUILD_ID OPERATOR_ID 2030-01-01T00:00:00Z
bash deploy/production/premium.sh grant GUILD_ID OPERATOR_ID permanent
bash deploy/production/premium.sh revoke GUILD_ID OPERATOR_ID
bash deploy/production/premium.sh history GUILD_ID
```

Choose one change at a time. A dated grant requires a future UTC timestamp. A grant replaces the current expiry. Changes lock the existing guild row and record the actor, flags and expiry transition in `guild_premium_audit` in the same transaction. The CLI uses Identity's runtime role. Playback refreshes its entitlement projection every 15 seconds. Guild membership and premium access are separate checks.

## 6. Enable automatic deployment

[Main verification and production release](../../.github/workflows/production.yml) runs the shared CI on main. Direct pushes use the changed files. Manual runs and the dispatch after a nightly backend merge run the full suite. Only verified backend revisions are eligible for deployment. Deployment stays disabled until explicitly enabled.

For the first transition from the legacy solution, follow the [one-time staging promotion](../../tools/ci/README.md#first-promotion) before the next scheduled merge. That promotion does not dispatch a release.

1. Generate a dedicated SSH key pair. Install the reviewed receiver on the server with `sudo install -o root -g root -m 0755 deploy/production/receive.sh /usr/local/bin/melodias-receive`. Update that copy when the receiver changes.
2. Restrict its public key in the `melodias` account's `authorized_keys` with the prefix `restrict,command="/usr/local/bin/melodias-receive"`. The key can deliver executable application code. Do not reuse it for interactive login.
3. Create a GitHub environment named `production` restricted to `main`. Configure any required reviewers. Set environment variable `MS_SSH_HOST` to the SSH hostname on port 22, and environment secrets `MS_SSH_PRIVATE_KEY` and `MS_SSH_KNOWN_HOSTS`. Use a known-hosts line for that exact hostname with a host key verified independently. Discord and database credentials stay on the host.
4. Set the **repository variable** `MS_DEPLOY_ENABLED` to `true` after the first deployment is healthy. Run the workflow on `main` or push a reviewed change through the release process. Set the variable to `false` to disable future deliveries.

Deployments serialize on the host. The receiver builds release-specific application images, validates Caddy and backs up the running databases before switching. A failed startup or HTTPS probe triggers an attempt to start the previous application images. A failed first deployment has no previous release. Inspect Compose and workflow logs before retrying. Failed candidates remain under `/opt/melodias/releases`.

A successful deployment updates `/opt/melodias/current` and keeps the previous link for application rollback. This is a single-host replacement with a possible interruption. It does not roll back data, credentials, or mutable third-party image tags. Keep schema changes backward compatible or plan a separate maintenance window. Keep the current and previous image tags and release directories when reclaiming disk space.

## Resource limits and restarts

Every service uses `restart: unless-stopped` and rotates five 10 MB JSON log files. A process that stays alive but fails a health check still needs monitoring. Keep Playback at one replica. Adapt the [limits](compose.yaml) to measured load with `docker stats` and leave room for the host, builds and backups.

| Services | Default CPU / memory per container | Environment overrides |
| --- | --- | --- |
| PostgreSQL × 4 | 1 / 512 MiB | `MS_DB_CPUS`, `MS_DB_MEMORY` |
| Gateway, Identity, Discovery, Playlists | 1 / 512 MiB | `MS_SERVICE_CPUS`, `MS_SERVICE_MEMORY` |
| Playback | 2 / 1 GiB | `MS_PLAYBACK_CPUS`, `MS_PLAYBACK_MEMORY` |
| Lavalink | 2 / 2 GiB | `MS_LAVALINK_CPUS`, `MS_LAVALINK_MEMORY` |
| Cipher | 1 / 512 MiB | `MS_CIPHER_CPUS`, `MS_CIPHER_MEMORY` |
| Caddy | 1 / 256 MiB | `MS_PROXY_CPUS`, `MS_PROXY_MEMORY` |
| Discovery proxy | 0.5 / 128 MiB | Fixed in the overlay |

Configure memory using Compose values such as `768m` or `2g`. These ceilings are starting points, not load-test results.
