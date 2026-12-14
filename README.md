# business

Contains the .NET Discord music bot, mobile API, Kotlin mobile application, shared storage projects, tests and runtime configuration.

## Overview

EqualizerGainConverter keeps editor bounds, native gain bounds and curve parameters as private named constants. The normalization divisor is derived from the curve base; validation, the requested exponential formula, inverse conversion and rounding behavior are unchanged.

EQ gain conversion uses the requested (4^(x/12)-1)/3 curve and its logarithmic inverse, preserving -12 -> -0.25, 0 -> 0 and +12 -> +1. Legacy mobile reads and bass-profile recognition use the same mapping.

The EQ editor now uses whole -12..+12 dB settings with dB/Hz band labels and a matching live graph. Shared backend conversion maps these to native Lavalink gains. New filter snapshots and schema-version-two presets store integer dB; legacy gain definitions remain readable without a database schema change.

Now Playing shows live eligible skip-vote counts and their listener threshold. The bot projects current-attempt votes for the shared API snapshot; AddSkipVoteProjection is required before running the updated bot/API. Mobile advanced EQ adds a live fifteen-band gain graph and arrow-ended scrolling.

Guild music settings use GET/POST /api/guilds/{guildId}/music-settings. Reads return confirmed preferences, guild roles and live Discord management rights. Updates require Manage Guild/Administrator, validate guild-local role identifiers and enqueue the durable guild_settings command. The bot rechecks permissions and premium before applying one preference through existing control/persistent-voice services. The API requires DISCORD_TOKEN for these fresh Discord reads; the existing Docker env_file supplies the shared environment. Rebuild the API and bot together. No database migration is added. The mobile implementation is documented in [serversettings](MobileApp/feature/serversettings/README.md).

The mobile [Discovery feature](MobileApp/feature/discovery/README.md) exposes recommendations, personal favorites and lyrics through authorized guild-context API routes. It reuses the bot's user-owned favorites storage and configured Lavalink sources; queue and playback changes continue through the existing bot command pipeline.

Preset persistence uses the dedicated `POST /api/guilds/{guildId}/playback/audio-effects/presets` endpoint with `name`, `commands` (draft setting edits, possibly empty) and `overwrite`. `POST /api/guilds/{guildId}/playback/audio-effects` rejects preset-save operations. Both routes retain authorization and durable HTTP 202 command acceptance; terminal bot completion determines success. The preset-save path persists a definition without committing filters to the live player.

Custom presets can save the edited draft without an earlier Apply and without changing live audio. Mobile sends a typed preset request to the dedicated preset endpoint; the API constructs the internal save operation, and the bot composes a definition from the authoritative snapshot under the existing save reservation, rechecks management/voice permissions, and persists it without committing filters to Lavalink. The dirty draft remains available for a later Apply. The custom-preset page uses a server callout and compact preset rows and ends with the create button and muted volume/24-7 exclusion note.

Mobile audio effects now use GET/POST `/api/guilds/{guildId}/playback/audio-effects` and the durable `audio_effects` command. The editor provides basic profiles, bass/speed/pitch, 15-band EQ, eight advanced controls, and paged guild custom presets. A validated settings batch commits once through existing voice/session reservations. Confirmed Lavalink filter snapshots are published through `guild_playback_state.audio_effects_json`; apply the additive `AddAudioEffectsSnapshot` migration or let bot startup apply pending migrations. Rebuild both `discord-bot` and `discord-api` plus the mobile app. Mobile effect tests are scaffolds; backend tests verify batch rejection, composition, and snapshot property names.

Mobile requester labels now use a separately captured display name while Discord mentions remain intact. REST and realtime snapshots resolve legacy mentions from stored mobile profiles; unresolved names are omitted rather than exposing markup. The additive `AddRequesterDisplayNames` migration retains names in queued occurrences and canonical batches.

Mobile server-volume control uses the authenticated durable `set_volume` command and existing voice authorization/audio reservations. Volume is 0-200%, acknowledged by Lavalink before persistence and playback snapshot publication. Apply the additive `AddPlaybackVolume` EF migration before running the updated API and bot. Mobile volume tests are scaffolds; backend repository tests cover range, isolation, and unchanged playback progress.

CurrentTrack mobile seeking is connected through an authenticated durable command and the existing bot seek service. Snapshots expose additive seek capability and playback attempt identity; execution fences stale gestures against replacement attempts. New seek tests are scaffolds only; live-device/audio acceptance remains outstanding.

- Filter commands verify normalized Lavalink readback before success. Bass profiles cover six low-frequency bands with peak gains 0.10/0.18/0.25. Live listening remains pending; filter acceptance and proposed premium sessions are recorded in `docs/plans/discord-response-design-audit.md` at repository root.

- Response titles and bodies use a consistent format where runtime data permits. The current 50-command title inventory and explicit unsupported cases are maintained in docs/plans/discord-response-design-audit.md.

- The response design follow-up uses confirmed skip/playnext metadata and committed clear/import counts. Saved-playlist formatting is owned by ResponseBuilder; list embeds omit generic footers. Search selection sends one menu without a cancel button or visible timeout instructions. Music status checks the Lavalink HTTP API with a three-second deadline; no session means not checked. Current design differences are recorded in docs/plans/discord-response-design-audit.md.

- Status embeds now use a separate localized author label, exact design accent colors and result-specific titles. Help uses localized design headers, navigation labels and separate prefix/slash blocks; see docs/plans/help-response-refactor.md for the implemented scope and remaining design differences.

- Help presentation responsibilities and unused response cleanup are documented in docs/plans/help-response-refactor.md. Canonical Discord names now use CommandNames; durable API identifiers remain compatible.

- Personal favorites expose only the `favorite` text/slash command; stored personal favorites remain shared through the existing service.

- Discord command guidance distinguishes waiting queues from saved playlists. Text commands use `queue` and `importPlaylist`; slash import uses `/playlist import`. Bilingual usage lists actual slash routes, options and confirmations.

- Contains the Discord music bot, authenticated mobile API, service contracts and PostgreSQL persistence.
- Includes a Kotlin multiplatform mobile application and the supporting Lavalink/Docker configuration.
- Separates runtime projects, automated tests and technical documentation. Native Components V2 help reuses existing pagination for localized category selection, seven-command pages and detailed text/slash guidance in one expiring message. Failed versioned edits retire their session; expiry cleanup has bounded gate waiting and late completed edits remove expired controls.

## Subfolders

### DC bot/

Runs the Discord music bot, command pipeline, and playback lifecycle.

**Files:**

- `DC bot.csproj`
- `Program.cs`

**Purpose:** Runs the Discord music bot, command pipeline, and playback lifecycle. Discord replies and channel notifications use localized embeds with contextual titles, severity icons and informational, success, warning and error presentation; long queue, playlist, help, favorite, lyrics and custom-preset results use caller-bound navigation buttons. Rejected embeds use bounded text fallbacks, including unknown commands and long lists; search selection preserves its result menu.

---

### API/

Exposes authenticated mobile HTTP and realtime operations through shared storage contracts.

**Files:**

- `API.csproj`
- `Program.cs`

**Purpose:** Exposes authenticated mobile HTTP and realtime operations through shared storage contracts. Guild-scoped requests require membership and active premium; denials return HTTP 403 with `PremiumRequired` and `not premium member`.

---

See the [legacy retirement inventory](docs/architecture/LegacyRetirement.md) for service ownership and remaining migration work.

### DC bot.Persistence/

Implements PostgreSQL repositories, EF mappings, and migrations.

**Files:**

- `DC bot.Persistence.csproj`
- `Db/BotDbContext.cs`

**Purpose:** Implements PostgreSQL repositories, EF mappings, and migrations.

---

### DC bot tests/

Contains unit, integration, and E2E test projects and scenarios.

**Files:**

- `DC bot tests.csproj`
- `README.md`

**Purpose:** Contains unit, integration, and E2E test projects and scenarios.

---

### MobileApp/

Contains the Kotlin multiplatform client and platform applications.

**Files:**

- `settings.gradle.kts`
- `build.gradle.kts`

**Purpose:** Authenticates users, displays guild/player state and submits commands to the API.

---

### lavalink-server/

Configures the external Lavalink audio server.

**Files:**

- `application.yaml`
- `README.md`

**Purpose:** Configures the external Lavalink audio server.

---

## Development and Runtime

### Build

```bash
dotnet restore "DC bot.sln"
dotnet build "DC bot.sln"
```

---

### Docker Compose

For the five-service staging stack and four isolated databases, follow the [local microservices guide](deploy/local/README.md). The commands below use the shared database.

Docker Compose builds the bot from `DC bot/Dockerfile`, reads local secrets from the repository-root `.env` file, and passes them to the container as environment variables. PostgreSQL and Lavalink host ports are bound to `127.0.0.1`; inside the Compose network the bot reaches them as `postgres` and `lavalink`. Lavalink configuration is sourced from `lavalink-server/application.yaml`.

---

### Test

```bash
dotnet test "DC bot tests/DC bot tests.csproj" --filter "Category=Unit"
dotnet test "DC bot tests/DC bot tests.csproj" --filter "Category=Integration"
dotnet test "DC bot tests/DC bot tests.csproj" --filter "Category!=E2E"
```

External E2E tests require real Discord/Lavalink configuration. Local pipeline E2E tests use isolated dependencies; the non-E2E command excludes both categories.

---

### Repository Hygiene

Do not commit local secrets, IDE state, build output, test result artifacts, coverage output, or scratch notes. The root `.gitignore` covers `.env`, `.env.*`, `bin/`, `obj/`, `TestResults/`, coverage files, IDE folders, and local Docker Compose overrides. `.dockerignore` keeps the same local artifacts out of Docker build context. Keep `.env.example`, source files, migrations, localization files, workflow files, and README files tracked.

---

### Application Startup

`Program.cs` delegates application startup to the runtime composition layer. Runtime startup responsibilities live under `DC bot/Startup/`:

- configuration loading
- service provider creation
- migration execution
- DSharpPlus 5 gateway/message/reaction/voice event-handler registration through `Startup/DependencyInjection/DiscordServiceCollectionExtensions.cs`
- command and reaction handler activation through `BotHandlerRegistrar`
- cancellation-token based runtime shutdown from `Program.cs` through `BotApplication` to `BotService`

`DiscordClientEventHandler` receives dependencies directly through constructor injection. `CommandHandlerService` and `HelpResponseBuilder` use `ICommandRegistry` instead of command service-location; `HelpCommand` delegates presentation to `IHelpResponseBuilder`. `BotServiceProviderFactory` composes focused DI modules under `Startup/DependencyInjection/`; `AddDiscordRuntime` wires Discord socket/session/guild/voice/message/reaction callbacks through DSharpPlus 5 builder APIs, while `BotHandlerRegistrar` enables the text command and reaction handlers after the service graph is built. Track identity persistence is centralized behind `ITrackSerializer`; queue item states use the explicit `QueueItemState` enum; saved playlists are persisted through playlist repository records and EF Core playlist entities.

---

### Queue and Playlist Model

Playlists use guild playback ownership and canonical batches. Canonical BatchId/BatchItemId remain long database keys; separate EnqueueGroupId values retain frontend grouping. Queue edits update canonical repeat items by stable ID, preserving history and duplicate tracks. Queue snapshot saving, cover artwork, limits, and mobile history remain available.

---

## Related Components

- [Current response design audit](docs/plans/discord-response-design-audit.md) - All 50 command entries, remaining differences and runtime validation limits.

- `docs/plans/music-command-roadmap.md` - Bot feature proposals and deployment verification backlog.
- `docs/plans/mobile-music-parity-roadmap.md` - API, command bridge and Android/iOS integration backlog.
- `docs/plans/discord-components-v2-help.md` - Implemented Components V2 help flow and outstanding live Discord acceptance checks.
- [Help response refactor](docs/plans/help-response-refactor.md) - Responsibility audit, exact component changes, unused legacy removals and validation limits.
- `docker-compose.yaml` - Local runtime stack.
- `readme_required_tests.md` - Required verification matrix and test policy.
- `DC bot/Startup/README.md` - Runtime composition and database migration startup.
- `DC bot tests/README.md` - Test layout and verification commands.
