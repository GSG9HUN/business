# How the five services work together

The [default Compose stack](../../docker-compose.yaml) has two entry points for user actions. Mobile clients call MobileGateway. Discord commands and voice events go straight to Playback. The gateway has no database. Each of the four other applications owns one PostgreSQL database.

[Local setup](../../deploy/local/README.md) · [Database ownership](DataOwnership.md) · [Live checks](../testing/LiveE2E.md)

## Service boundaries

Each database owner has its own Core, Contracts, Infrastructure and Persistence projects. The API or Playback host composes the implementations, authenticates callers and maps request and response types. Core defines the repository interfaces and coordinates workflows. Persistence implements storage, including database health probes and transaction-sensitive operations. Infrastructure implements outbound HTTP and protocol adapters.

| Owner | Where to follow a workflow |
| --- | --- |
| Playback | [Core](../../src/Services/Playback/MelodiasMario.Playback.Core) coordinates premium refresh, queue capture and playback views. [Persistence](../../src/Services/Playback/MelodiasMario.Playback.Persistence) owns the PostgreSQL lease and event reads. [Infrastructure](../../src/Services/Playback/MelodiasMario.Playback.Infrastructure) owns Discord and Lavalink bindings, event handlers, player sessions and recovery adapters. The host composes the runtime, retains its lease and runs the HTTP and command workers. |
| Playlists | [PlaylistAccessService](../../src/Services/Playlists/MelodiasMario.Playlists.Core/Playlists/PlaylistAccessService.cs) checks the lifetime and scope of Identity grants. [PlaylistTrackWriter](../../src/Services/Playlists/MelodiasMario.Playlists.Core/Playlists/PlaylistTrackWriter.cs) validates materialized tracks before the repository acquires the guild lock. |
| Discovery | [Core](../../src/Services/Discovery/MelodiasMario.Discovery.Core) validates favorite revision batches, orders synchronized lyrics and removes duplicate recommendations. The API maps search results to its wire models. The [Lavalink adapter](../../src/Services/Discovery/MelodiasMario.Discovery.Infrastructure/Tracks/LavalinkDiscoveryProvider.cs) translates Spotify and YouTube track IDs into radio queries. |
| Identity | [Guild workflows](../../src/Services/Identity/MelodiasMario.Identity.Core/Guilds/UseCases) coordinate roster changes, membership and premium decisions. The API maps the resulting observations to client replies. |
| MobileGateway | [Gateway workflows and clients](../../src/Gateways/MelodiasMario.MobileGateway/README.md) share one assembly. Core coordinates owner requests through interfaces. Infrastructure signs and sends the HTTP calls. |

Run `node tools/architecture/check-project-dependencies.mjs --self-check` from the repository root to inspect MSBuild project references. Cross-service calls can reference the other owner's Contracts project. The shared InternalHttp project is available to adapters and hosts. Run `dotnet test tests/Architecture` to check solution membership, isolated projects, deployment paths and realtime contracts.

## Database access

The four database owners use EF Core with the Npgsql provider and register context factories in Persistence. Discovery uses `DiscoveryDbContext` for favorites, revision history and search preferences. Identity and Discovery create a context per operation. Playlist repositories share the factory's scoped `PlaylistDbContext` so writes, receipts and advisory locks use one transaction. Playback uses a fresh context per retry and maps its outbox in both the command and runtime contexts.

Read paths project only the required fields. Queue recovery and guild membership changes use conditional updates within the existing serializable or guild-generation transaction. Playback reads the stream head and event page under repeatable read. Playlists reads both in a single left join.

All application reads and writes use typed EF queries, tracked inserts and edits, or set-based mutations. Preference edits use change tracking. Conditional writes, multi-column replacements and bulk updates use a single database statement. A concurrent first insert is retried only for the expected unique constraint. Login reconciliation takes a user lock and ordered shared guild locks. Roster writes take the corresponding exclusive guild lock before checking the generation. Playback serializes outbox appends per guild and shares the original transaction and connection with a separate EF change tracker.

[PostgreSQL mappings](../../src/BuildingBlocks/PostgreSql) provide typed session functions for locks, operation origins, readiness checks and notifications. The lease rejects reconnection after losing its unpooled session. Only the dedicated command listener uses a native `LISTEN` subscription. Deployment SQL in [migrations](../../deploy/migrations) remains the schema authority. Deploy all Identity writers together so they use the same locking protocol.

## Request paths

An arrow points from the caller to the service it contacts. The four application-to-application routes out of MobileGateway use signed HTTP. Responses travel back on the same connection.

```mermaid
flowchart TD
    M["Mobile client"] -->|"REST and SignalR"| G["MobileGateway"]
    D["Discord commands"] --> P["Playback"]
    G -->|"Login and access"| I["Identity"]
    G -->|"Player and commands"| P
    G -->|"Catalog"| L["Playlists"]
    G -->|"Search and favorites"| S["Discovery"]
    P -->|"Access and entitlements"| I
    P -->|"Playlist operations"| L
    P -->|"Search and recommendations"| S
    L -->|"Access checks"| I
```

| Caller | Destination | What crosses the boundary |
| --- | --- | --- |
| Mobile client | [MobileGateway](../../src/Gateways/MelodiasMario.MobileGateway/MobileApi.cs) | Public HTTP under `/api` and SignalR at `/hubs/mobile`. The default host binding is `127.0.0.1:5281`. |
| MobileGateway | [Identity](../../src/Services/Identity) | Discord OAuth, sessions, profiles, guild membership and access decisions. |
| MobileGateway | [Playback](../../src/Services/Playback) | Player and queue snapshots, settings, command submission, status and event polling. |
| MobileGateway | [Playlists](../../src/Services/Playlists) and [Discovery](../../src/Services/Discovery) | Playlist reads and edits go to Playlists. Search, favorites and picker preferences go to Discovery. |
| Playback | Identity, Playlists and Discovery | Playback obtains premium grants from Identity and delegates catalog and discovery work. [Playlist clients](../../src/Services/Playback/MelodiasMario.Playback.Infrastructure/Clients/Playlists/PlaylistOwnerRegistration.cs) distinguish Discord operations (`playback`) from queued mobile operations (`playback-mobile`). |
| Playlists | Identity | Checks authorization for operations that require an Identity decision. |

Only Playback runs the Discord bot and controls voice playback. It connects to Lavalink on `lavalink:2333`. Discovery reaches the node through the [read-only proxy](../../deploy/local/discovery.conf.template), which accepts authenticated GET requests for `/v4/info`, `/v4/loadtracks`, `/v4/loadsearch` and `/v4/lyrics`. A successful search alone does not establish that the bot can join voice or play a track.

## Internal HTTP and authorization

The [token issuer](../../src/BuildingBlocks/MelodiasMario.InternalHttp/Security/InternalTokenIssuer.cs) creates a signed JWT for one destination with a 60-second lifetime. The caller uses the configured key for that relationship. The receiving service validates the token and checks the scope required by its endpoint. The mobile app uses its own session at the gateway.

The [gateway command client](../../src/Gateways/MelodiasMario.MobileGateway/Infrastructure/Clients/PlaybackCommandClient.cs) and [Playback endpoints](../../src/Services/Playback/MelodiasMario.Playback.Host/BotCommands/PlaybackCommandEndpoints.cs) illustrate three distinct scopes.

| Internal route | Scope | Check |
| --- | --- | --- |
| `POST /internal/v1/playback/commands` | `actor_id` and `guild_id` | The delegated user and guild must match the submitted command. |
| `GET /internal/v1/playback/commands/{id}` | `sub` | Playback checks the command owner. The gateway also checks current guild access before returning status. |
| `GET /internal/v1/playback/events?guildId=…&after=…` | Gateway service | The event feed rejects delegated claims. Omitting `after` reads the current stream head. |

## Following a mobile pause command

```mermaid
sequenceDiagram
    participant M as Mobile client
    participant G as MobileGateway
    participant P as Playback
    participant B as playback_db
    M->>G: POST pause
    G->>P: Submit scoped command
    P->>B: Commit pending command and outbox event
    P-->>G: Accepted with command ID
    G-->>M: 202 Accepted and status location
    B-->>P: Wake the worker after commit
    P->>B: Claim work and record Started
    P->>P: Execute the player action
    P->>B: Record Done or Failed and append event
    G->>P: Poll guild events after cursor
    P-->>G: Ordered event page
    G-->>M: SignalR update for authorized subscriber
```

For `POST /api/guilds/{guildId}/playback/pause`, **202 means accepted**. Follow the returned `Location` at `GET /api/commands/{commandId}` to check the outcome. The worker can run as soon as the transaction commits, so a client may see a terminal state on its first read.

For a retry of the same operation, send the same `Idempotency-Key` and payload. The [command repository](../../src/Services/Playback/MelodiasMario.Playback.Persistence/BotCommands/BotControlCommandsRepository.cs) scopes the key by guild, user and command type. Reusing the key with a different payload causes a conflict. If the client omits the header, the gateway creates a new key for each submission.

## Command wake-up and client updates

These paths serve different consumers. Neither requires MobileGateway to connect to PostgreSQL.

| Mechanism | Consumer | Behavior after a missed message |
| --- | --- | --- |
| PostgreSQL `NOTIFY bot_control_commands` | [Playback command worker](../../src/Services/Playback/MelodiasMario.Playback.Infrastructure/BotCommands/BotControlWorker.cs) | The notification wakes a listener. The worker drains durable commands on startup, after wake-up or timeout, and polls when LISTEN is unavailable. |
| [Transactional outbox](../../src/Services/Playback/MelodiasMario.Playback.Persistence/Messaging/OutboxRepository.cs) | [Gateway event consumer](../../src/Gateways/MelodiasMario.MobileGateway/Realtime/Listening/PlaybackEventConsumer.cs) | Playback writes events in the mutation transaction. The gateway polls active guilds by version, skips duplicates and refreshes snapshots on a gap. |
| [SignalR hub](../../src/Gateways/MelodiasMario.MobileGateway/Realtime/MobileUpdatesHub.cs) | Authenticated mobile connections | Join with `JoinGuildAsync` after connecting or reconnecting. The hub checks access and starts the subscription from the current head. Query command status explicitly for a missed result. |

Playback retains up to 1,024 events per guild and returns at most 128 per page. The outbox channel names `queue_updates`, `playback_state_updates`, `guild_bot_status_updates` and `bot_control_command_updates` identify event types. They are separate from the worker's PostgreSQL notification channel.

On a new subscription or a stream gap, the gateway captures player, queue and bot-status snapshots. It checks the stream head again before publishing and retries if it changed during the read. Command updates go to the requesting user's guild group after an access check. The [Playback event ID reference](PlaybackEvents.md) describes diagnostic logs, a separate set of identifiers.
