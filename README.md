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

See [service boundaries](docs/architecture/Microservices.md#service-boundaries) for the application workflows, storage adapters, HTTP clients and dependency checks.

## Mobile command notifications

The app sends `X-Operation-Id` for writes. The gateway forwards a validated UUID to participating services. Realtime events may include `originOperationId` for [mobile feedback](MobileApp/core/realtime/README.md#foreground-notifications). Authorization, command IDs and retry keys stay independent.

New Compose volumes initialize automatically. For existing volumes, back up Playback, Playlists and Discovery, then stop the affected services and gateway. Check their installed versions before running the corresponding scripts as the database owner. For Playback or Playlists at version 3, apply that service's 004 script first. Skip 004 on version 4 volumes.

```sh
docker compose exec -T playback-db psql -X -U postgres -d playback_db -v ON_ERROR_STOP=1 -1 -f /migration/004_command_origin.sql
docker compose exec -T playlist-db psql -X -U postgres -d playlist_db -v ON_ERROR_STOP=1 -f /migration/004_command_origin.sql
```

Apply each following migration once to its version 4 database. The Playback and Playlists migrations clear retired command origins on retained events. They preserve the event rows and stream revisions.

```sh
docker compose exec -T playback-db psql -X -U postgres -d playback_db -v ON_ERROR_STOP=1 -1 -f /migration/005_operation_origin.sql
docker compose exec -T playlist-db psql -X -U postgres -d playlist_db -v ON_ERROR_STOP=1 -f /migration/005_operation_origin.sql
docker compose exec -T discovery-db psql -X -U postgres -d discovery_db -v ON_ERROR_STOP=1 -f /migration/005_operation_origin.sql
```

Start the updated Playback, Playlists and Discovery services before the gateway. Older clients ignore the optional event field.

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
requests a reconnect. In DSharpPlus 5.0.0-nightly-02574 (build f600936) that
handler calls TryReconnectAsync, which identifies. For a previously ready
shard, GatewayResumeTransport maps the request to a local resumable close
(4000) and prevents the SDK's immediate normal close from invalidating the
session. DSharpPlus owns the resume URL, session, sequence and opcode 6.
The adapter retains the initial query parameters on the resume URL. A
non-resumable INVALID_SESSION falls back to IDENTIFY. Recheck this adapter
and GatewayResumeTests on SDK upgrades. A RESUMED retains the current epoch.
A new READY invalidates pending requests and prior loss observations.

The voice worker checks the bot's own Discord voice state via REST on a
cache miss. A different channel blocks a move. Failed reads leave the state
unknown. Unknown state permits a bounded voice refresh and blocks cleanup.
A connected remote player survives stale SDK state. A missing player requires
both a 404 and a valid session inventory without that guild.

After 5 seconds of confirmed loss the worker tries current matching credentials
first. If stale, unavailable or ineffective, it requests the same voice channel
without leaving. It waits up to 6 seconds for both bot VOICE_STATE_UPDATE and
guild VOICE_SERVER_UPDATE, in either order. Discord may omit events when the
channel is unchanged. Check the two received flags in the voice refresh log.
A fresh pair triggers a new ownership check and Lavalink read. For an existing
disconnected player the PATCH contains only voice and uses noReplace=true.
A missing player can also receive retained playback state.

Allow 10 seconds after repair and at least 20 seconds of loss before full
recovery. A new gateway epoch, node, generation, destination or observation
gap over 15 seconds resets the window. Before releasing an existing player
the worker verifies Discord REST, Lavalink and current ownership again.
Inspect Phase=PreCleanup for the final verdict. No schema or environment
changes are required.

The MelodiasMario.Playback.Recovery meter exposes playback.recovery.duration
in seconds. The action label distinguishes gateway_reconnect (opcode 7 to
RESUMED or READY), voice_credentials (paired event wait), voice_repair
(first repair attempt to observed connection or escalation) and
playback_interruption (observed voice loss during active playback until
a connected, advancing position for the same queue item). The last measure
uses sampled Lavalink updates. It cannot measure silence at a listener's
device. A gateway reconnect by itself does not start the interruption timer.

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

[CI](.github/workflows/ci.yml) selects Android, backend or both from the Git diff. Use `Required checks` for branch protection. See the [CI guide](tools/ci/README.md) for path rules, model snapshots and the first promotion to main.

The [nightly E2E workflow](.github/workflows/dotnet-e2e.yml) uses a dedicated Discord bot and temporary databases. See [live checks](docs/testing/LiveE2E.md) for required secrets and manual voice and device checks.

## Development

- [C# conventions](docs/architecture/CSharpConventions.md)
- [Playback event IDs](docs/architecture/PlaybackEvents.md)
- [Lavalink](lavalink-server/README.md)

Use a `refactor/ms-*` branch against `refactor/microservices`. Keep MobileApp unchanged during backend work. The nightly workflow can merge staging-trunk into main. Coordinate release approval before targeting staging-trunk.
