# Run the five services locally

This is a staging stack for a dedicated Discord test bot. The existing `docker-compose.yaml` and `deploy/compose.microservices.yaml` still start the shared-storage version. Run the following commands at the repository root with Docker Compose v2.24.4 or newer and Python 3.

## First start with empty databases

1. Run `python3 deploy/local/configure.py`. It generates unique internal keys and passwords in a private `.env.microservices` and refuses to replace it. Keep this file with the volumes. Editing a password does not rotate a PostgreSQL role. Never commit the generated file or print expanded Compose settings to shared logs.
2. Set `MS_DISCORD_TOKEN`, `MS_DISCORD_OAUTH_CLIENT_ID` and `MS_DISCORD_OAUTH_CLIENT_SECRET` in that file. Use a test application with the bot's privileged intents enabled. Stop any other process using the same token. Register the exact `MS_DISCORD_OAUTH_REDIRECT_URI` in Discord. Adjust the port and callback together if 5281 is occupied. The Android deep link defaults to `myapp://auth`. Use a reachable callback for physical devices. Provider credentials are optional and affect which music sources work.
3. Validate and start the private stack. Keep the default `MS_DB_INIT=fresh` for new empty volumes.

```sh
docker compose --env-file .env.microservices -f docker-compose.microservices.yaml config --quiet
docker compose --env-file .env.microservices -f docker-compose.microservices.yaml up -d --build --wait --wait-timeout 360
docker compose --env-file .env.microservices -f docker-compose.microservices.yaml ps
curl -fsS http://127.0.0.1:5281/health/ready
```

For repeated commands in Bash, set `export COMPOSE_ENV_FILES=.env.microservices` in this terminal. Then `docker compose -f docker-compose.microservices.yaml up -d --build` also works. Use `logs -f playback` to check the Discord connection and `down` to stop without removing data. Do not use `down -v` on data you want to keep. Avoid overriding the project name with the legacy project name.

MobileGateway is the only published application, bound to loopback. It requires the four owners to be ready before starting. Its readiness endpoint alone does not guarantee continuing downstream availability. The Playback container runs MelodiasMario.Playback.Host directly and maps only playback_db. The shared database bot is a separate rollback entry point. Only Playback connects to Discord voice. Discovery can reach the four allowed Lavalink GET routes through a separate authenticated proxy. Each PostgreSQL server is on a dedicated internal network. Only its application's restricted runtime credential is passed to the application.

The database entrypoint runs only on empty volumes. Changing the mode on an existing volume cannot trigger a new import. A failed initialization, mismatched mode or pending import keeps database health red. Inspect database logs and the original settings before attempting recovery. Use a separate project for a new attempt.

## Import a restored legacy copy

Use a separate checkout with its own generated secrets. The following procedure is for an isolated rehearsal. It never mounts a legacy volume. Back up the source, verify it by restoring to a separate instance, preserve guild language files, and use that restored source. Confirm its EF history includes `20261213090000_AddPlaybackOutbox`. Keep exports and libpq credentials in protected locations outside Git. Record source and target names, writer credentials, checksums and the rollback point. Stop and fence old writers, reconcile pending commands and keep both sets of applications stopped during the final transfer.

Set `MS_DB_INIT=import` **before** creating a new project. Match the three playlist limits to the source. Supply the test settings above so Compose can validate the file. Start only the databases without `--wait`. Health stays red until release.

```sh
docker compose --env-file .env.microservices -p mm-import -f docker-compose.microservices.yaml -f deploy/local/import.yaml up -d identity-db playlist-db discovery-db playback-db
```

The temporary override publishes database ports only on 127.0.0.1. Use PostgreSQL 16 clients with private connection profiles and the corresponding generated admin credentials. Wait for initialization to finish and confirm each database is accepting connections. Use separate read-only accounts for audits.

| Target | Port | Transfer procedure |
| --- | --- | --- |
| identity_db | 15432 | [Identity](../migrations/identity/README.md) already has its schema and grants. Import users, memberships, sessions, guilds and languages. Compare ordered exports. |
| playlist_db | 15433 | [Playlists](../migrations/playlists/STAGING.md) already has v2 and grants. Verify bundle checksums and all guild references against Identity. |
| discovery_db | 15434 | [Discovery](../migrations/discovery/README.md) already has v3 with writes disabled. Use the forward transfer and parity checks to activate it. |
| playback_db | 15435 | [Playback](../migrations/playback/README.md) has only the runtime role. Run the documented prepare, freeze, transfer, verify and activate sequence against the restored source. |

Never repeat the schema steps already performed above. Verify table counts, hashes, sequences, permissions, activation and the rollback copy. Only after manual parity review run the following. The release script checks version and activation flags under the runtime credentials. It cannot certify that a source export was complete.

```sh
bash deploy/local/release-import.sh --verified mm-import
docker compose --env-file .env.microservices -p mm-import -f docker-compose.microservices.yaml -f deploy/local/import.yaml down
docker compose --env-file .env.microservices -p mm-import -f docker-compose.microservices.yaml up -d --build --wait --wait-timeout 360
```

Keep `MS_DB_INIT=import` for these volumes. Before enabling users, check real Discord commands, voice playback, mobile OAuth, guild settings and SignalR. If any verification fails, stop the new stack and keep writers fenced. Before new writes, revert to the verified pre-transfer snapshot and compatible images. After new writes, reconcile owner changes using the linked rollback procedures before reopening the old stack. Never run both writers against the same workload.

## Automated coverage

`bash tests/LocalStack/verify.sh` uses its own disposable project and generated secrets. It replaces Discord connectivity and the external audio provider with test doubles. The five .NET hosts use real owner databases. The test checks authenticated mobile requests, search, queue reads, playlist creation and persistence after complete container recreation. It verifies historical command status and foreign-user denial across restart. After stopping the writers it checks migration history and compares each restored database to its source, including schema, table data and sequences. It removes only its disposable volumes. See the [roadmap recheck](../../docs/architecture/Phase28Recheck.md) for live acceptance and rollback requirements.
