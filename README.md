# Melódiás Márió

The backend runs a Discord music bot and a mobile HTTP and SignalR gateway. The [mobile client](MobileApp/README.md) is a separate Kotlin project.

## Run the services

Start with the [local setup guide](deploy/local/README.md). It covers credential generation, the Discord OAuth callback, volume reuse and shutdown. Use a dedicated test bot and keep only one process connected with that token.

```sh
python3 deploy/local/configure.py
# Set the Discord token and OAuth credentials in .env.microservices before continuing.
docker compose --env-file .env.microservices -f docker-compose.microservices.yaml config --quiet
docker compose --env-file .env.microservices -f docker-compose.microservices.yaml up -d --build --wait --wait-timeout 360
```

The [five-service stack](docker-compose.microservices.yaml) initializes four independent PostgreSQL databases on first start. It never imports records from the old database. Only MobileGateway publishes an application port, on loopback. The default [shared database stack](docker-compose.yaml) still serves the compatibility build. Running plain `docker compose up` selects that older stack.

| Project | Responsibility | Database |
| --- | --- | --- |
| [MobileGateway](src/Gateways/MelodiasMario.MobileGateway) | Public REST, SignalR, authenticated owner calls | None |
| [Identity](src/Services/Identity) | OAuth, sessions, guild membership, premium access and language | identity_db |
| [Playback](src/Services/Playback) | Discord, Lavalink, queue, settings, recovery, durable commands and events | playback_db |
| [Playlists](src/Services/Playlists) | Catalog, artwork, tracks, playlist import and queue snapshots | playlist_db |
| [Discovery](src/Services/Discovery) | Search, picker preferences, favorites, lyrics and recommendations | discovery_db |

Owner services exchange signed requests. Each owns its data and checks the caller and resource scope. The gateway exposes command status under `/api/commands/{id}` and the hub under `/hubs/mobile`. Playback holds the session lease and publishes changes through its outbox. See the [API contract tests](tests/InternalHttp) and [dependency rules](tests/Architecture/ProjectDependencyTests.cs).

## Build and test

Use the .NET SDK specified in [global.json](global.json). The persistence tests require Docker. The stack checks use generated credentials and simulated external services.

```sh
dotnet build MelodiasMario.sln
dotnet test MelodiasMario.sln --no-build --filter 'Category!=E2E'
bash tests/LocalStack/verify.sh
```

The compatibility build still uses `DC bot.sln` and the original EF schema history. Its test runner also links service tests. Do not add those duplicate results to the standalone test totals.

## Development

- [C# conventions](docs/architecture/CSharpConventions.md)
- [Playback event IDs](docs/architecture/PlaybackEvents.md)
- [Shared-stack source inventory](docs/architecture/LegacyRetirement.tsv)
- [Lavalink](lavalink-server/README.md)

Use a `refactor/ms-*` branch against `refactor/microservices`. Keep MobileApp unchanged during backend work. The nightly workflow can merge staging-trunk into main. Coordinate release approval before targeting staging-trunk.
