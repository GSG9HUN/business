# Legacy retirement, phase 28

[Full roadmap recheck](Phase28Recheck.md) · [File inventory](LegacyRetirement.tsv) · [Release gate](ReleaseGate.md) · [Baseline tests](BaselineTests.md)

The five legacy projects contained 453 C# files at [the phase 27 merge](https://github.com/GSG9HUN/business/commit/a415ac010b015d446ec111c8ed3a35f9a08223c1). Phase 28A closes 31 paths and introduces one temporary read interface under Persistence. Phases 28B and 28D each retire four legacy test files. Phases 28E and 28F each retire two more. At the end of 28F the 411 open paths included 50 API sources, 162 bot sources, 144 persistence sources (78 migration files) and 55 tests. Older folder READMEs describe the baseline. Use the inventory for current ownership and retirement conditions.

## Phase 28A

All 25 sources in `DC bot.Contracts` have been removed from that project. Identity owns session, profile and guild membership models. Playback owns playback state and persistent voice. The local playlist store implements the Playlists repository interface directly. The legacy API still needs a narrow read interface for user data. Remove it with its final caller.

No database objects or mobile wire names change in this step. Both [default Compose](../../docker-compose.yaml) and [baseline Compose](../../deploy/compose.microservices.yaml) still build the old API. Removing its project now would break those builds.

## Phase 28B

The [Identity](../../tests/InternalHttp/GatewayIdentityTests.cs) and [Discovery](../../tests/InternalHttp/GatewayDiscoveryTests.cs) tests exercise public HTTP routes through MobileGateway. They cover ticket exchange, profiles, guild authorization, default presence and discovery data. The Identity suite still verifies session creation and missing-user behavior. The remaining legacy API callers in `DC bot tests` still need their project reference.

Run `bash deploy/migrations/discovery/rehearse-fixture.sh` with Docker Compose to verify [Discovery routing](../../deploy/compose.discovery-rehearsal.yaml). The isolated network runs the real MobileGateway and Discovery images with disposable PostgreSQL and a simulated provider. Signed test services supply Identity access and Playback metadata. The Playlists destination is intentionally unreachable. The probe has no gateway-to-Discovery signing key and uses public mobile routes. Bot operations use a separate Playback credential.

The rehearsal checks anonymous and denied requests, search, stale playback, favorite ownership, lyrics, provider timeout and outage, restart persistence and rollback. It publishes no ports. This verifies the Discovery path only. Keep both legacy entry points until the remaining owners and realtime flows have been exercised together.

## Phase 28C

The [local stack](../../deploy/local/README.md) runs five applications with separate PostgreSQL instances for the four owners. Its entry point is `docker-compose.microservices.yaml`. The two legacy entry points still use shared storage. At this stage Playback still started through the bot executable.

## Phase 28D

The [playlist](../../tests/InternalHttp/GatewayPlaylistTests.cs), [queue](../../tests/InternalHttp/GatewayQueueTests.cs) and [save from queue](../../tests/InternalHttp/GatewayQueuePlaylistTests.cs) tests replace 14 legacy cases. Run them with the following command.

```sh
dotnet test tests/InternalHttp --filter 'FullyQualifiedName~GatewayQueue|FullyQualifiedName~GatewayPlaylist'
```

The gateway sends signed requests to the in-memory Playback and Playlists endpoints. The tests use simulated Identity responses and storage doubles. They check membership and premium denial, creation conflicts, artwork selection, occurrence order, requester lookup batches and idempotency conflicts. Database transaction and restart checks still require the separate PostgreSQL suites.

Playback filters foreign rows from waiting and display results before serialization. This preserves the valid part of a mixed queue without sending other guilds' data to the gateway. The gateway still rejects an invalid owner response. Saving a playlist still rejects the entire selection if an occurrence belongs to another guild.

## Phase 28E

[Access tests](../../tests/InternalHttp/GatewayGuildAccessTests.cs) exercise the mobile skip and settings routes against Identity. They check that membership precedes premium and that a denial stops the request before Playback. [Settings tests](../../tests/InternalHttp/GatewayGuildSettingsTests.cs) use the signed MobileGateway, Playback and Identity endpoints with simulated Discord and storage. The tests verify string role IDs, read-only access, validation, the queued payload, caller-supplied and generated command keys, and HTTP 202 responses.

The command repository double captures the expected pending record. Tests invoke the Playback update use case separately to exercise permission loss, removed roles, premium expiry and Identity failure between acceptance and execution. Live voice and asynchronous worker delivery still require staging verification.

[Registration tests](../../tests/Playback/UnitTests/Service/GuildPremiumRegistrationTests.cs) cover the legacy and remote entitlement paths. [Discord settings tests](../../tests/Playback/UnitTests/Service/ConfigureMusicUseCaseTests.cs) cover read-only display, role mentions, role clearing and invalid switches.

```sh
dotnet test tests/InternalHttp --filter 'FullyQualifiedName~GatewayGuild'
dotnet test "DC bot tests" --filter 'FullyQualifiedName~GuildPremiumRegistrationTests|FullyQualifiedName~ConfigureMusicUseCaseTests'
```

## Phase 28F

[Command status tests](../../tests/InternalHttp/GatewayCommandStatusTests.cs) follow the public HTTP 202 Location through MobileGateway. They exercise signed Playback and Identity requests with simulated storage. They check the command key, successful and failed results, missing or foreign commands, inconsistent owner replies and loss of membership or premium between polls.

[Playback event tests](../../tests/InternalHttp/GatewayPlaybackEventTests.cs) serve scripted event pages through the authenticated Playback endpoint. The gateway retries failed sends, skips duplicate IDs and versions, drains partial pages and discards a snapshot when the stream changes during capture. Tests also cover invalid streams, cross-guild events, reconnects and access checks before each command notification.

The WebSocket case runs the gateway worker and SignalR hub in TestServer. A subscriber receives the original command event and its generic update for their own commands. HTTP status remains lowercase while the SignalR payload keeps the original state casing. The scripted feed does not exercise PostgreSQL outbox delivery or a physical mobile device.

```sh
dotnet test tests/InternalHttp --filter 'FullyQualifiedName~GatewayCommandStatus|FullyQualifiedName~GatewayPlaybackEvent|FullyQualifiedName~ReconnectAfterGatewayRestart'
```

## Updating the inventory

Each row identifies one repository-relative source path. Keep historical paths as `done` after removal. Add a separate `open` row for any new legacy path, including a move between legacy projects. The architecture tests compare open paths with all C# files under the five roots, excluding bin and obj.

| Decision | Required work |
| --- | --- |
| MOVE | Transfer the remaining responsibility to the listed owner and update callers. |
| SPLIT | Route distinct responsibilities to their owners before removing the source. |
| DELETE | Verify the replacement and remove the source after its last consumer switches. |
| KEEP | Preserve migration history and snapshots until a verified archive and restore are available. |
| AUDIT | Check runtime registration, indirect consumers and test coverage before choosing a disposition. |

## Remaining sequence

1. Move the remaining API test file, `DiscoveryRoutingTests.cs`, to the gateway and Discovery or Playback tests as appropriate. Keep legacy registration checks while the old hosts run. Remove the test project’s API reference once its last caller is gone. Compare HTTP responses, authorization and realtime events. Switch both Compose entry points after parity checks, then remove the API and unused reads.
2. Transfer the remaining bot host responsibilities and local storage callers. Rehearse each owner database cutover with one writer at a time. Preserve a tested rollback path.
3. Move remaining regression tests to their owners. Retire unused projects, solution entries, images and CI jobs together. Archive migration history after backup and restore checks.
4. Verify the gateway and four service images, migration drift on all four databases, mobile and Discord smoke tests, and rollback before release.

## Phase 28G and remaining changes in the combined PR

Playback.Host now runs the Discord SDK, voice, workers and internal endpoints directly against playback_db. The owner uses signed Identity, Discovery and Playlists calls. The rollback executable retains shared storage and local adapters. The test project no longer references API. Standalone Playback, Playlists and Discovery suites join Identity in MelodiasMario.sln.

The [recheck](Phase28Recheck.md) records 211 remaining paths and the evidence required before release. Earlier sections describe their respective integration tips.
