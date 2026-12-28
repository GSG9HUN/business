# Melódiás Márió

The backend runs a Discord music bot and a mobile HTTP and SignalR gateway. The [mobile client](MobileApp/README.md) is a separate Kotlin project.

## Deploy to production

Follow the [single-host production guide](deploy/production/README.md) for the cutover from the old bot, HTTPS, resource limits, backup and restore checks, premium access and GitHub Actions deployment. Automatic deployment requires explicit activation after the first healthy release.

## Run locally

Start with the [local setup guide](deploy/local/README.md). It covers credential generation, the Discord OAuth callback, volume reuse and shutdown. Use a dedicated test bot and keep only one process connected with that token.

```sh
python3 deploy/local/configure.py
# Set the Discord token and OAuth credentials in .env before continuing.
docker compose config --quiet
docker compose up -d --build --wait --wait-timeout 360
```

The [default Compose stack](docker-compose.yaml) starts five applications and initializes four independent PostgreSQL databases on new volumes. It never imports records from the old database. Only MobileGateway publishes an application port. It defaults to loopback. See [local gateway access](deploy/local/README.md#local-gateway-access) for USB and Wi-Fi clients. Keep the same credentials for existing volumes. See the [setup guide](deploy/local/README.md) before upgrading an existing deployment.

| Project | Responsibility | Database |
| --- | --- | --- |
| [MobileGateway](src/Gateways/MelodiasMario.MobileGateway) | Public REST, SignalR, authenticated owner calls | None |
| [Identity](src/Services/Identity) | OAuth, sessions, guild membership, premium access and language | identity_db |
| [Playback](src/Services/Playback) | Discord, Lavalink, queue, settings, recovery, durable commands and events | playback_db |
| [Playlists](src/Services/Playlists) | Catalog, artwork, tracks, playlist import and queue snapshots | playlist_db |
| [Discovery](src/Services/Discovery) | Search, picker preferences, favorites, lyrics and recommendations | discovery_db |

## Discord guild membership

Enable **Server Members Intent** for the bot in the Discord Developer Portal.
Playback reads the Discord member list on installation and guild availability.
Identity stores only matches with existing mobile accounts. A verified removal
revokes those memberships and retains premium and language settings.
The Gateway delivers `GuildMembershipChanged` to affected subscribers on its
existing revision cycle. Deploy the Gateway and the mobile client together.

New Compose volumes initialize automatically. For an existing Identity volume
at schema version 2, apply this migration once before upgrading the services.

```sh
docker compose exec -T identity-db psql -X -U postgres -d identity_db -v ON_ERROR_STOP=1 -f /migration/003_guild_membership.sql
```

## Discord Gateway and voice recovery

[Discord opcode 7](https://docs.discord.com/developers/events/gateway-events#reconnect)
requests reconnect and resume when possible. In DSharpPlus 5.0.0-nightly-02574
(build f600936), GatewayClient.HandleEventsAsync handles RECONNECT with
TryReconnectAsync when AutoReconnect is enabled. That path identifies after
HELLO. The socket-error path can call TryResumeAsync. Check for Event=READY
(new Gateway epoch) or Event=RESUMED in Playback logs. Neither event proves
that the Lavalink player was lost. Re-check this behavior when upgrading the SDK.

The voice worker compares Discord voice state, SDK registration and Lavalink REST.
A connected player survives a missing SDK registration or stale credentials.
An orphan is left untouched until ownership can be established. A missing player
requires both a 404 and a valid session inventory without that guild. A fresh
startup can join immediately after verifying absence.

For an owned player, repeated missing or disconnected observations allow a
voice repair after 5 seconds with matching Discord credentials. Allow 10 seconds
after a repair and at least 20 seconds of loss before full recovery. Unknown
evidence, a sample gap over 15 seconds, a new READY, a new node connection or
a new generation or destination invalidates prior loss evidence. Inspect
Phase=PreCleanup for the final verdict and match flags. Stable healthy checks
use Debug. No schema or environment changes are required.

To check a live reconnect, keep a seekable track playing with 24/7 enabled.
Record its queue occurrence and position. After a Gateway RECONNECT with a
healthy Lavalink player, verify uninterrupted position, the same queue occurrence
and no stop or disconnect. Repeat with a paused track and check it remains paused.

## Architecture

- [Service map and command flow](docs/architecture/Microservices.md) follows a mobile pause request through signed HTTP, Playback, PostgreSQL and SignalR. It explains how to check command status at `/api/commands/{commandId}` and how clients receive updates at `/hubs/mobile`.
- [Database ownership](docs/architecture/DataOwnership.md) maps tables to their services, explains the two `guild_data` tables and lists the schema versions expected on startup.
- [API contract tests](tests/InternalHttp) and [dependency rules](tests/Architecture/ProjectDependencyTests.cs) cover the public behavior and project boundaries.

## Build and test

Use a stable .NET 10 SDK matching [global.json](global.json). The persistence tests require Docker. The stack checks use generated credentials and simulated external services.

```sh
dotnet build MelodiasMario.sln
dotnet test MelodiasMario.sln --no-build --filter 'Category!=E2E'
bash tests/LocalStack/verify.sh
bash tests/Production/verify.sh
bash tests/Production/release.sh
```

For a manual check against real Discord, Lavalink and an Android device, use the [live E2E checklist](docs/testing/LiveE2E.md). These steps are separate from the automated suite.

## Development

- [C# conventions](docs/architecture/CSharpConventions.md)
- [Playback event IDs](docs/architecture/PlaybackEvents.md)
- [Lavalink](lavalink-server/README.md)

Use a `refactor/ms-*` branch against `refactor/microservices`. Keep MobileApp unchanged during backend work. The nightly workflow can merge staging-trunk into main. Coordinate release approval before targeting staging-trunk.
