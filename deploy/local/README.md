# Run the five services locally

This is a staging stack for a dedicated Discord test bot. The existing `docker-compose.yaml` and `deploy/compose.microservices.yaml` still start the shared-storage version. Run the following commands at the repository root with Docker Compose v2.24.4 or newer and Python 3.

## First start with empty databases

1. Run `python3 deploy/local/configure.py`. It generates unique internal keys and passwords in a private `.env.microservices` and refuses to replace it. Keep this file with the volumes. Editing a password does not rotate a PostgreSQL role. Never commit the generated file or print expanded Compose settings to shared logs.
2. Set `MS_DISCORD_TOKEN`, `MS_DISCORD_OAUTH_CLIENT_ID` and `MS_DISCORD_OAUTH_CLIENT_SECRET` in that file. Use a test application with the bot's privileged intents enabled. Stop any other process using the same token. Register the exact `MS_DISCORD_OAUTH_REDIRECT_URI` in Discord. Adjust the port and callback together if 5281 is occupied. The Android deep link defaults to `myapp://auth`. Use a reachable callback for physical devices. Provider credentials are optional and affect which music sources work.
3. Validate and start the private stack.

```sh
docker compose --env-file .env.microservices -f docker-compose.microservices.yaml config --quiet
docker compose --env-file .env.microservices -f docker-compose.microservices.yaml up -d --build --wait --wait-timeout 360
docker compose --env-file .env.microservices -f docker-compose.microservices.yaml ps
curl -fsS http://127.0.0.1:5281/health/ready
```

For repeated commands in Bash, set `export COMPOSE_ENV_FILES=.env.microservices` in this terminal. Then `docker compose -f docker-compose.microservices.yaml up -d --build` also works. Use `logs -f playback` to check the Discord connection and `down` to stop without removing data. Do not use `down -v` on data you want to keep. Avoid overriding the project name with the legacy project name.

MobileGateway is the only published application, bound to loopback. It requires the four owners to be ready before starting. Its readiness endpoint alone does not guarantee continuing downstream availability. The Playback container runs MelodiasMario.Playback.Host directly and maps only playback_db. The shared database bot is a separate rollback entry point. Only Playback connects to Discord voice. Discovery can reach the four allowed Lavalink GET routes through a separate authenticated proxy. Each PostgreSQL server is on a dedicated internal network. Only its application's restricted runtime credential is passed to the application.

## Database lifecycle

PostgreSQL runs [init.sh](init.sh) only when it creates a volume. Each service starts with its own empty database. No shared database connection, dump or guild language file is needed. There is no automatic data transfer. Keep the same Compose project name and credentials to reuse the current volumes.

If startup fails, inspect the affected database logs and correct the cause. The health check requires a completed initialization. Do not remove an existing volume or edit its readiness markers to force startup.

## Offline verification

Run `bash tests/LocalStack/verify.sh` from the repository root with Docker. It creates a unique disposable project and test credentials. Discord and the audio provider are simulated. The test exercises signed mobile requests, search, playlists, queue reads, command ownership, restart and clean shutdown. It verifies schema, permissions, row contents and sequences by restoring backups of the four disposable service databases. Its cleanup removes only that project's volumes.
