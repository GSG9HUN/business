# Phase 28 recheck against the microservices roadmap

**Decision — keep the release gate closed.** The isolated deployment can build its five applications without compiling a legacy project. The default stack, rollback path and part of the CI suite still depend on the shared database. Do not start both bots or send this branch to staging-trunk.

## Baseline and scope

The supplied HTML roadmap identifies [68c8af3d](https://github.com/GSG9HUN/business/commit/68c8af3da220b56bd0e4b756130e4117939e2f6f). It is an ancestor of the integration tip [dff402e1](https://github.com/GSG9HUN/business/commit/dff402e12ca3f1a25ebc3ec42211affea9d97397) after #139. The baseline-to-branch MobileApp diff is empty. The plan is consistent with the migration history, including the owner boundaries and phase sequence. Commit ancestry alone cannot establish which copy of the plan was used.

I checked the 1,065 roadmap mapping rows against tracked paths. These include repeated targets, splits and suggested new files. Every baseline C# path under the five original projects occurs in the source map. The [live inventory](LegacyRetirement.tsv) separately accounts for files added during migration. The roadmap's 50 text command paths and 41 unique slash module paths now exist. Playlist commands and repeat modes share modules. All 50 named use-case files exist. The exception to the proposed directory layout is SetGuildLanguageUseCase under Identity.Core/Language instead of Guilds. The separate language feature stays with Identity.

## Review by phase

The middle column identifies concrete implementation or automated checks. The right column lists remaining acceptance work. A test with a simulated dependency does not establish a successful deployment.

| Phase | Evidence in this branch | Still to verify or retire |
| --- | --- | --- |
| 00 | [Release policy](ReleaseGate.md), baseline SHA, MobileApp guard and [CI](../../.github/workflows/dotnet-microservices.yml) | Reviewed public response samples, live smoke and release approval. Nightly staging-to-main remains enabled in the workflow. |
| 01 | [Architecture tests](../../tests/Architecture/ProjectDependencyTests.cs) check the 22 production projects under src and their dependency directions. | Remove legacy build entry points only after their callers have moved. |
| 02 | Signed internal requests, authorization tests, private networks, health endpoints, timeouts and event polling. | Trace one real request end to end, including timeout, redaction and denial. A ready gateway alone cannot prove all downstream services are available. |
| 03–05 | [Identity](../../tests/Identity), GatewayIdentityTests, GatewayGuildAccessTests and GuildPremiumRegistrationTests cover authentication, ownership, language and entitlements. | Test OAuth with the unchanged mobile app, token rotation, old sessions, guild removal and language fallback with imported data. |
| 06 | [Identity migration](../../deploy/migrations/identity) and runtime grants. | Reconcile users, memberships, premium expiry and the separate guild language JSON export. |
| 07–09 | [Playlists tests](../../tests/Playlists), GatewayPlaylistTests and signed Discord rename and queued replay checks. | Exercise provider-backed add/import, permissions, artwork and deletion confirmation with the test bot. |
| 10–11 | GatewayQueuePlaylistTests, PlaylistSnapshotEndpointTests, PlaylistOutageTests and [copy/rollback scripts](../../deploy/migrations/playlists). | Reconcile order, duplicate occurrences, receipts and sequence floors on a sanitized copy. Recheck pause/skip during an outage with active audio. |
| 12–14 | [Discovery tests](../../tests/Discovery), picker, lyrics, recommendation, search routing and [provider rehearsal](../../deploy/migrations/discovery). | Verify actual provider credentials, quota, cancellation, autoplay fallback and favorite ownership after import. |
| 15–17 | Playback session, control, seek, presentation and position tests in the [Playback suite](../../tests/Playback). | Exercise a stale callback, delayed connection and interrupted seek on a real node. |
| 18 | Preset transaction tests now use the owner SQL and restricted login. AdvancedFilterTests check the adapter. | Verify actual node filter capabilities and restoration after reconnect. |
| 19–20 | Queue read and gateway coverage, owner queue batch and repeat tests, outbox rollback on forced failure. | Reconcile queue positions, requester lookup, claims and historical occurrences after the source freeze. |
| 21–23 | Track start, continuation, leave, recovery, music settings and vote/skip tests. | Test join/leave, repeat, autoplay, skip and persistent voice recovery during active playback. |
| 24 | GatewayCommandStatusTests and GatewayPlaybackEventTests cover HTTP 202, polling, lost sends, reconnect, stream replacement and access revocation. The stack probe checks a persisted historical command before and after restart. | Interrupt a worker and gateway with a physical subscriber. Check reconnect, final status and single delivery of the effect. |
| 25 | [Runtime tests](../../tests/InternalHttp/PlaybackRuntimeTests.cs) resolve 50 text handlers and all 41 slash modules without Discord login. The compatibility suite checks help and localization. | Execute all 50 commands via their applicable entry points with a dedicated bot, including grouped commands, aliases and permission failures. |
| 26 | [Playback.Host](../../src/Services/Playback/MelodiasMario.Playback.Host) owns Discord, Lavalink, workers, lease and HTTP. PlaybackDbContext maps 11 tables. Streams, outbox and activation use SQL. [Migration rehearsal](../../deploy/migrations/playback) checks fencing, parity and pre-transfer restore. | Run a restart during playback and loss of the owner lease against real voice. Verify exactly one session owner. |
| 27 | [Gateway route inventory](../../tests/InternalHttp/MobileGatewayTests.cs) checks 44 HTTP method/path pairs plus hub authentication. Settings and signed cross-service tests cover owner calls. | Compare sanitized response bodies and SignalR messages to the deployed app. Exercise mobile OAuth, settings, queue and reconnect on a device. |
| 28 | [Isolated Compose](../../docker-compose.microservices.yaml), separate roles and volumes, five image builds, four migration rehearsals and the restore check below. | Remove the remaining shared-stack dependencies after the rehearsal, switch default deployment and CI, then rerun the entire release gate. |

## Files still in legacy projects

The count fell from 411 to 211 open C# paths since #139. The inventory includes two new rollback adapters. Its 245 closed decisions include work before this PR. The 211 open decisions comprise 91 deletions conditional on caller removal, 30 splits, 12 moves and 78 retained migration files. Counts refer to files, not missing features.

| Root | Open | Removal condition |
| --- | ---: | --- |
| API | 50 | Replace the shared-storage API in both legacy Compose files and the remaining build jobs after public contract and device acceptance. |
| DC bot | 18 | Retire the shared startup graph, local playlists, local picker, premium and language adapters once rollback no longer uses them. |
| DC bot.Persistence | 127 | Remove 49 shared model, adapter and repository files with their final callers. Preserve the 78 EF migration and snapshot files with a reproducible migration tool for archived databases. |
| DC bot tests | 16 | Port the mixed-store, legacy registration and dedicated Discord tests or preserve them with the archived rollback suite. Remove legacy test links only after equivalent CI execution. |
| DC bot.Contracts | 0 | The architecture test prevents this project from returning. |

The old test project still compiles linked service tests for existing CI. The three new service test projects run independently of it. Four compatibility cases under tests/Playback are explicitly excluded from the standalone build and run in the rollback suite. Existing namespaces such as DC_bot and API.Services.Playback are retained for source compatibility. Project references and startup registrations determine runtime ownership.

## Verification and release order

1. Run the two solution builds and the checks below. Docker is needed for Testcontainers. Use the existing migration CI jobs for the separate owner transfer rehearsals. Avoid counting the linked cases twice.
2. Run the [isolated stack check](../../tests/LocalStack/verify.sh). It starts empty owner databases, records schema fingerprints before the applications run and checks the expected version lists. It exercises mobile requests across container recreation, stops application writers and restores a custom-format dump for each owner into a new disposable database in the same fixture cluster. The check compares schema and grants, per-table row counts and sorted row digests, and sequence values including is_called. It checks runtime drift against fresh SQL. It cannot detect an incorrect migration that produces the same bad baseline each time.
3. Rehearse on an approved sanitized snapshot using the [import guide](../../deploy/local/README.md). Back up the shared source, role grants, migration history, sequences and external language preferences. Restore to an isolated cluster with equivalent roles and record the backup identifier, image revisions, checksums and measured recovery time. Verify source-to-target counts and ownership under each restricted login. Never put tokens, exports or connection strings in the evidence.
4. Fence old writers, drain or reconcile started commands, verify all four targets and activate one bot. Capture results for the outstanding live checks above. Simulate an outage and perform a timed rollback drill. Before new writes, restore compatible images and the verified source state. After writes, fence both sides and reconcile owner changes before resuming the old writer. A Git revert cannot restore the database.
5. After acceptance, move CI to standalone suites, replace legacy Compose and solution references, and use the inventory to remove callers before adapters. Preserve the rollback revision and migration archive. Recheck the nightly workflow and obtain explicit release approval before a staging PR. Database destruction requires a separate retention decision.

```bash
git diff --exit-code 68c8af3da220b56bd0e4b756130e4117939e2f6f HEAD -- MobileApp/
dotnet build MelodiasMario.sln
dotnet build "DC bot.sln"
dotnet test MelodiasMario.sln --no-build
dotnet test "DC bot tests" --no-build --filter 'Category!=E2E'
bash tests/LocalStack/verify.sh
```
