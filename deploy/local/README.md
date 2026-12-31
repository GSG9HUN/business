# Run the five services locally

The root Compose file uses the ASP.NET Core Production environment. Hosts require valid credentials at startup. Internal HTTP stays on private Compose networks. This configuration alone does not publish or deploy the bot. Use a dedicated test bot, Docker Compose v2.24.4 or newer and Python 3.

## Existing installations

Check [database ownership and versions](../../docs/architecture/DataOwnership.md) before upgrading. If your Playback and Discovery volumes still use the setup metadata from PR 142, follow the [one-time upgrade](#existing-service-volumes-from-pr-142) before starting the new images.

Stop the previous stack with its original Compose file and credentials before starting another bot with the same token. Keep backups of your configuration and volumes. Never use `down -v` for persistent data.

- Already using the five services? Keep the existing project name (default `melodias-microservices`) and all generated secrets. Move any unrelated `.env` to a secure location before renaming `.env.microservices` to `.env`. Alternatively, pass `--env-file .env.microservices` to each Compose command. Do not generate replacement credentials.
- Coming from the shared database? Securely archive its `.env` outside the repository and follow the first-start steps below. The new databases start empty. The old volume is neither imported nor deleted.

## Optional authentication and voice settings

The same settings work in the local `.env` and production `service.env`. Existing files can omit them. Add only the lines you want to change and keep the original generated keys. Compose uses the defaults below for missing or empty values.

| Variable | Default | Purpose |
| --- | --- | --- |
| `MS_APP_AUTH_ISSUER` | `melodias-local` | Issuer of mobile access tokens |
| `MS_APP_AUTH_AUDIENCE` | `mobile` | Intended recipient of mobile access tokens |
| `MS_MUSIC_JOIN_DEADLINE` | `00:00:30` | Playback voice connection timeout |
| `MS_MUSIC_LEAVE_DEADLINE` | `00:00:15` | Playback voice disconnection timeout |

Identity and MobileGateway share both token settings. Changing either invalidates access tokens with the old claims. Use positive durations in `hh:mm:ss` for the timeouts. Apply local changes with `docker compose up -d --wait`.

## Client and preset formats

Use `playlistName` in playlist creation requests. A request with only `name` returns HTTP 400. Saved audio presets use schema 2 with integer dB values. Schema 1 presets are unsupported and are never applied or converted. Recreate any that you still need.

## First start with empty databases

1. Run `python3 deploy/local/configure.py` (Windows: `py -3 deploy/local/configure.py`). It replaces each `GENERATE_HEX` and `GENERATE_BASE64` placeholder with a separate random value in a private `.env` and refuses to replace existing files. Keep this file with the volumes. Editing a password does not rotate a PostgreSQL role. Never commit the generated file or print expanded Compose settings to shared logs.
2. Set `MS_DISCORD_TOKEN`, `MS_DISCORD_OAUTH_CLIENT_ID` and `MS_DISCORD_OAUTH_CLIENT_SECRET` in that file. Use a test application with the bot's privileged intents enabled. Stop any other process using the same token. Register the exact `MS_DISCORD_OAUTH_REDIRECT_URI` in Discord. Adjust the port and callback together if 5281 is occupied. The Android deep link defaults to `myapp://auth`. Use a reachable callback for physical devices. Provider credentials are optional and affect which music sources work.
3. Validate and start the private stack.

```sh
docker compose config --quiet
docker compose up -d --build --wait --wait-timeout 360
docker compose ps
curl -fsS http://127.0.0.1:5281/health/ready
```

Use `docker compose logs -f playback` to check the Discord connection and `docker compose down` to stop without removing data.

MobileGateway is the only published application and defaults to loopback. It requires the four owners to be ready before starting. Its readiness endpoint alone does not guarantee continuing downstream availability. The Playback container runs MelodiasMario.Playback.Host directly and maps only playback_db. Only Playback connects to Discord voice. Discovery can reach the four allowed Lavalink GET routes through a separate authenticated proxy. Each PostgreSQL server is on a dedicated internal network. Only its application's restricted runtime credential is passed to the application.

## Local gateway access

Local Compose uses `MS_GATEWAY_HOST=127.0.0.1` and `MS_GATEWAY_PORT=5281` when these settings are missing or empty. The Gateway listens on port 8080 inside Docker. The production overlay removes this mapping and publishes only Caddy.

- **Laptop or USB** — Keep the defaults and use `http://localhost:5281/api`. For an Android device with USB debugging enabled, run `adb reverse tcp:5281 tcp:5281` to use the same URL on the device.
- **Wi-Fi** — Set `MS_GATEWAY_HOST` in the existing `.env` to the laptop's LAN IPv4 address, for example `192.168.1.20`. This binds only that interface. Use `MS_GATEWAY_HOST=0.0.0.0` for both localhost and all IPv4 interfaces. Restrict inbound connections to trusted devices. Local HTTP is unencrypted.

Apply the change and inspect the published port without regenerating credentials.

```sh
docker compose up -d
docker compose port mobile-gateway 8080
```

On Wi-Fi, open `http://192.168.1.20:5281/health/ready` from the phone and use `http://192.168.1.20:5281/api` as the client base URL. Substitute the laptop's actual IP and port. Never use `0.0.0.0` as a client address. For Discord sign-in, register a reachable callback matching `MS_DISCORD_OAUTH_REDIRECT_URI`. Changing the bind address does not change the callback. Restore `127.0.0.1` and rerun Compose to return to laptop-only access.

## Database lifecycle

PostgreSQL runs [init.sh](init.sh) only when initializing an empty data directory. Identity, Playback, Playlists and Discovery each start with an empty database. MobileGateway has no database. No shared database connection, dump or guild language file is needed. There is no automatic data transfer. Keep the same Compose project name and credentials to reuse the current volumes.

If startup fails, inspect the affected database logs and correct the cause. The health check requires a completed initialization. Do not remove an existing volume or edit its readiness markers to force startup.

## Offline verification

Run `bash tests/LocalStack/verify.sh` from the repository root with Docker. It creates a unique disposable project and test credentials. Discord and the audio provider are simulated. The test exercises signed mobile requests, search, playlists, queue reads, command ownership, restart and clean shutdown. It verifies schema, permissions, row contents and sequences by restoring backups of the four disposable service databases. Its cleanup removes only that project's volumes.

For real voice playback, OAuth and device synchronization, follow the separate [live E2E checklist](../../docs/testing/LiveE2E.md).

## Mobile operation origins

For existing Playback, Playlists and Discovery volumes follow the [schema 5 upgrade steps](../../README.md#mobile-command-notifications). New volumes apply these migrations during initialization.

## Existing service volumes from PR 142

Skip this section on new volumes and on databases that already have `playback_schema_migrations` and `discovery_status.installed_versions`. For the earlier five-service deployment, stop the application containers, keep the same keys, take verified backups and run each applicable transaction once as the database owner before starting the new images. These operations retire only setup metadata. They do not read a shared database or move application data. Stop on any error. Investigate a disabled owner before proceeding.

```sh
docker compose stop mobile-gateway playback discovery playlists identity
docker compose up -d --wait playback-db discovery-db
docker compose exec -T playback-db psql -X -U postgres -d playback_db -1 -v ON_ERROR_STOP=1 <<'SQL'
DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM public.playback_cutover WHERE version = 1 AND activated AND activated_at IS NOT NULL) THEN
        RAISE EXCEPTION 'Expected an enabled Playback deployment';
    END IF;
END $$;
ALTER TABLE public.playback_cutover RENAME TO playback_schema_migrations;
ALTER TABLE public.playback_schema_migrations RENAME COLUMN activated_at TO applied_at;
ALTER TABLE public.playback_schema_migrations ALTER COLUMN applied_at SET NOT NULL,
    ALTER COLUMN applied_at SET DEFAULT now(), DROP COLUMN activated,
    DROP CONSTRAINT IF EXISTS playback_cutover_version_check;
SQL
docker compose exec -T discovery-db psql -X -U postgres -d discovery_db -1 -v ON_ERROR_STOP=1 <<'SQL'
DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM public.discovery_status WHERE active AND versions = ARRAY[1,2,3]) THEN
        RAISE EXCEPTION 'Expected an enabled Discovery deployment';
    END IF;
END $$;
DROP VIEW public.discovery_status;
CREATE VIEW public.discovery_status AS
    SELECT array_agg(version ORDER BY version) AS installed_versions FROM public.discovery_schema_migrations;
GRANT SELECT ON public.discovery_status TO discovery_runtime;
DROP TABLE public.discovery_cutover;
SQL
```

The two transactions are independent. If the second fails, correct the cause and retry only the second. The older images require the original schema, so restore the backups before rolling back. Start the new stack with the normal Compose command after both transactions succeed.
