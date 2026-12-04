# Microservices release gate (phase 00)

## Branch and deployment policy

The integration branch `refactor/microservices` starts from `staging-trunk` commit `68c8af3da220b56bd0e4b756130e4117939e2f6f`. Do not merge the older refactor/cleanArchitecture branch.

All incremental changes use refactor/ms-* branches from the accepted integration tip and draft/review PRs into refactor/microservices. No direct writes or auto-merge into staging-trunk or main. Independent workstreams may branch from the same accepted tip if they do not depend on unmerged changes; shared solution/DI/dispatcher/Compose work has one owner. Recheck CI on the updated base before merge. Dependent work must wait for its prerequisite acceptance.

The existing nightly-staging-trunk-merge.yml can merge staging-trunk into main automatically after build, EF and non-E2E checks. Keep incomplete migration work out of staging-trunk. Existing production workflows, Compose, mobile wire contracts and MobileApp remain unchanged. The new CI is scoped to the integration branch and does not change repository protection rules.

## Phase 00 exit criteria

See [BaselineTests.md](BaselineTests.md). Require actual build/test/EF/Compose evidence and separately reviewed live smoke, sanitized golden contracts and database backup/restore. Record blocked or skipped checks explicitly. A draft PR is not acceptance. No phase 01 migration until prerequisites are accepted.

## Planned dependency lanes

- 00 -> 01 -> 02 -> 03: shared foundation, communication and ownership.
- Identity 04–06; playback session groundwork 15 may run independently after relevant foundation is accepted.
- Playlists 07–11 and Discovery 12–14 can proceed independently once required Identity contracts and their own prerequisites exist.
- Playback 16–23 uses the accepted session, queue, claim, transport and recovery boundaries; dependencies are reviewed per PR. Cross-service features require the corresponding service contracts and verified clients.
- Utility 25 may be parallel if its host dependencies are stable.
- 24, 26, 27, 28: integration/cutover/final release gates; verify the exact prerequisites rather than assuming numerical order implies independence.

Each PR records source SHA, scope, owners, cross-service contract changes, actual checks, blockers, rollback and related PRs. One active implementation/writer per feature. Core remains SDK/EF/ASP.NET independent, no cross-service business project references. One command = one Use Case; shared implementation is not duplicated.

## Cutover and rollback

Service database separation is a separate migration, not an ordinary namespace move. Require a rehearsal against a sanitized snapshot, explicit data ownership, service-only DB roles, migration history and sequence validation, single-writer handover, rollback or forward-recovery plan and reconciliation of writes. No real database operations in CI. A source revert does not undo a DB cutover.

Keep Discord gateway and playback session owner in the same host; never activate a second live bot/session owner during rollout. Maintain compatibility with public REST/SignalR and durable command status. Final release PR into staging-trunk requires complete phase 28 acceptance and explicit release approval; coordinate the nightly merge and deployment beforehand.

## Scope of this PR

Adds dedicated CI, isolated test Compose and gate documentation. No production code, existing solution, legacy workflows, MobileApp or database schema changes. The additional MelodiasMario.sln is deferred to phase 01 when skeleton projects are added: current desktop CI runs an unqualified dotnet build and two root solution files would make that ambiguous. Phase 01 must update that command to explicitly target the legacy solution before introducing the second solution.

Rollback phase 00 by reverting its added files. No schema or runtime changes are made here.
