# Legacy retirement, phase 28A

[File inventory](LegacyRetirement.tsv) · [Release gate](ReleaseGate.md) · [Baseline tests](BaselineTests.md)

The five legacy projects contained 453 C# files at [the phase 27 merge](https://github.com/GSG9HUN/business/commit/a415ac010b015d446ec111c8ed3a35f9a08223c1). Phase 28A closes 31 paths and introduces one temporary read interface under Persistence. That leaves 423 files across four projects, including 78 migration files. Older folder READMEs describe the baseline. Use the inventory for current ownership and retirement conditions.

## What changed

All 25 sources in `DC bot.Contracts` have been removed from that project. Identity owns session, profile and guild membership models. Playback owns playback state and persistent voice. The local playlist store implements the Playlists repository interface directly. The legacy API still needs a narrow read interface for user data. Remove it with its final caller.

No database objects or mobile wire names change in this step. Both [default Compose](../../docker-compose.yaml) and [baseline Compose](../../deploy/compose.microservices.yaml) still build the old API. Removing its project now would break those builds.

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

1. Move legacy API behavior tests and the Discovery routing probe to MobileGateway and service clients. Compare HTTP responses, authorization and realtime events. Switch both Compose entry points after parity checks, then remove the API and unused reads.
2. Transfer the remaining bot host responsibilities and local storage callers. Rehearse each owner database cutover with one writer at a time. Preserve a tested rollback path.
3. Move remaining regression tests to their owners. Retire unused projects, solution entries, images and CI jobs together. Archive migration history after backup and restore checks.
4. Verify the gateway and four service images, migration drift on all four databases, mobile and Discord smoke tests, and rollback before release.
