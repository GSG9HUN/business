# Microservices migration — baseline tests (phase 00)

## Source of truth

- Repository: GSG9HUN/business.
- Source: staging-trunk at `68c8af3da220b56bd0e4b756130e4117939e2f6f`.
- Integration branch: `refactor/microservices`.
- Current solution: `DC bot.sln`; five projects, .NET SDK 9.0.312 from global.json.
- Current production Compose: `docker-compose.yaml`; postgres, lavalink, yt-cipher, discord-api (5281:8080), discord-bot.
- Existing test inventory: [readme_required_tests.md](../../readme_required_tests.md). Its historical results are not a fresh run against the pinned commit.
- Existing CI: dotnet-desktop.yml, dotnet-e2e.yml, nightly-staging-trunk-merge.yml.

## Automated checks

The new workflow `dotnet-microservices.yml` runs on PRs into the integration branch and pushes to it. It does not use real Discord credentials or run E2E by default.

| Check | Evidence required |
| --- | --- |
| Legacy solution restore / Debug and Release build | GitHub Actions logs |
| Unit and integration / non-E2E tests | TRX including executed, failed and skipped cases |
| EF pending model changes | CLI exit status |
| MobileApp unchanged | git diff vs pinned source |
| Isolated Compose validation and legacy host image builds | Compose job logs |
| Disposable PostgreSQL fixture dump and restore | Compose job logs and restored fixture assertion |
| Live Discord / Lavalink / API / SignalR smoke | Separate test environment; manual gate, not covered by fixture test |
| Actual database backup + restore rehearsal | Separate sanitized snapshot, checksum/counts/constraints; manual gate |
| Golden HTTP and SignalR payloads / errors / statuses | Capture sanitized fixtures from pinned baseline; manual gate |

At creation, all runtime checks are **not run by the author**. Record actual workflow run URL, SHA, counts, failures/skips, smoke evidence and reviewer approval before declaring phase 00 accepted. A green fixture restore is not a production database migration rehearsal.

## Local verification

From repo root:

```bash
dotnet restore "DC bot.sln"
dotnet build "DC bot.sln" --configuration Debug --no-restore
dotnet build "DC bot.sln" --configuration Release --no-restore
dotnet test "DC bot tests/DC bot tests.csproj" --configuration Debug --no-build --filter "Category!=E2E" --logger trx --results-directory TestResults
dotnet ef migrations has-pending-model-changes --project "DC bot.Persistence/DC bot.Persistence.csproj" --startup-project "DC bot.Persistence/DC bot.Persistence.csproj" --no-build
```

EF tool version: 9.0.10, as used in existing CI. Non-E2E integration tests may need Docker/Testcontainers. Inspect local AGENTS.md before further edits; it is not tracked at the baseline.

## Isolated Compose

Create a dedicated env file outside the repo with test-only Discord/OAuth/signing/provider credentials (see .env.example). Export its absolute path as MS_TEST_ENV_FILE, unique MS_TEST_POSTGRES_PASSWORD and MS_TEST_LAVALINK_PASSWORD, and a distinct lowercase project name MS_TEST_PROJECT. Never use a production Discord token or DB. The standalone test stack uses no fixed container names, its own volume and network, no published database/Lavalink ports, and an ephemeral loopback API port. The live profile is opt-in. The CI job starts only disposable PostgreSQL; no bot connection.

```bash
docker compose --env-file "$MS_TEST_ENV_FILE" -p "$MS_TEST_PROJECT" -f deploy/compose.microservices.yaml --profile live config --quiet
docker compose --env-file "$MS_TEST_ENV_FILE" -p "$MS_TEST_PROJECT" -f deploy/compose.microservices.yaml --profile live build discord-api discord-bot
# Only with separate approved test credentials:
docker compose --env-file "$MS_TEST_ENV_FILE" -p "$MS_TEST_PROJECT" -f deploy/compose.microservices.yaml --profile live up -d --wait
docker compose --env-file "$MS_TEST_ENV_FILE" -p "$MS_TEST_PROJECT" -f deploy/compose.microservices.yaml port discord-api 8080
# Inspect readiness and run HTTP/Discord/SignalR smoke cases below.
docker compose --env-file "$MS_TEST_ENV_FILE" -p "$MS_TEST_PROJECT" -f deploy/compose.microservices.yaml --profile live down
```

Do not remove volumes unless confirmed disposable. Do not copy production data or secrets into the repo or Actions artifacts.

## Contract inventory (source inspection; not runtime golden fixtures)

Public prefix /api, SignalR /hubs/mobile. Preserve HTTP verb, route, auth, content type, response status/shape, error codes, identifier formatting, command ID, ordering and semantics.

| Route prefix | Operations |
| --- | --- |
| /api/auth | POST /discord/start, GET /discord/callback, POST /exchange, /refresh, /logout |
| /api/guilds | GET /, /{guildId} |
| /api/profile | GET /, /me; PATCH /settings |
| /api/guilds/{guildId}/player | GET / |
| /api/guilds/{guildId}/playback | POST /{commandName}, /seek, /volume; GET and POST /audio-effects; POST /audio-effects/presets; PATCH /repeat-mode |
| /api/guilds/{guildId}/queue | GET /; POST /enqueue, /shuffle; DELETE /, /{trackNumber:int}; PATCH /{trackIndex:int}/move-to/{targetIndex:int} |
| /api/guilds/{guildId}/playlists | GET /; POST /, /import, /from-queue |
| /api/playlists | GET /{playlistId:long}; PATCH /{playlistId:long}/rename, /artwork; DELETE /{playlistId:long}; POST /{playlistId:long}/load, /tracks; DELETE /{playlistId:long}/tracks/{trackNumber:int} |
| /api/guilds/{guildId}/music-search | GET /, /capabilities |
| /api/guilds/{guildId}/discovery | GET /{kind}; POST /favorites/current; DELETE /favorites/{favoriteId:long} |
| /api/guilds/{guildId}/music-settings | GET /; POST / |
| /api/commands | GET /{commandId} |
| /api/status | GET / |

Hub methods: JoinGuildAsync, LeaveGuildAsync, JoinUserUpdatesAsync, LeaveUserUpdatesAsync. Event-name source: src/Services/Playback/MelodiasMario.Playback.Core/BotCommands/MobileRealtimeEventNames.cs. Command-name source: src/Services/Playback/MelodiasMario.Playback.Core/BotCommands/BotControlCommandTypes.cs. Preserve all wire names including guild_settings, viewList, savePlaylist and moveToIndex. Constants alone do not prove dispatcher support; trace API paths before migrating.

## Manual acceptance matrix

- Auth start/callback/exchange/refresh rotation/logout, invalid/expired/revoked token, guild membership and premium access.
- Playlist CRUD, artwork, import/add/remove, queue snapshot create (ordering, duplicate occurrences), load and limits; guild FK deletion semantics.
- Search capabilities, search picker, favorites, lyrics, recommendations; provider failures/timeout.
- Playback join, play, pause/resume, seek, volume, all filter types/presets, skip vote/threshold and DJ bypass, previous, repeat/repeat-list, natural end, autoplay, queue ordering/claim, 24/7 and recovery/restart.
- Durable commands: accepted/pending/started/success/failure/interruption; duplicate execution avoidance; Discord response and reconnect.
- SignalR initial snapshot, update names/payloads, group authorization, disconnect/reconnect, stale subscription and token revocation.
- Backup actual sanitized DB and restore into a fresh isolated database; verify migration history, row counts, sequences, FK constraints and queue/attempt consistency. Save evidence without credentials or PII.

The full baseline remains blocked until required checks are reviewed. Do not infer success from the existence of this document.
