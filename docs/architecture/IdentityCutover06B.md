# Phase 06B — Identity activation

Draft implementation tracking. Phase 06A owner persistence exists but is not registered by the Identity host. Phase 07 still uses legacy adapters. No activation is authorized by this document.

## Implementation sequence

- [ ] Inventory legacy API, Discord, queue/repeat/playlist transaction callers and realtime membership joins; record each caller, replacement and writer.
- [ ] Implement authenticated owner endpoints and typed clients with resource-level authorization; never treat phase 02 probes as entitlement checks.
- [ ] Wire owner repositories and OAuth services behind disabled-by-default activation; readiness must reflect actual dependencies. Preserve public HTTP contracts and single-use OAuth state/ticket ownership.
- [ ] Resolve guild projection, premium admission/revocation and deletion semantics; preserve local atomic capacity checks and legacy FK targets. Obtain explicit approval of consistency policy.
- [ ] Implement realtime membership reconciliation and async guild language client/cache invalidation.
- [ ] Configure isolated private deployment and restricted identity_db role; reconcile SQL baseline and EF model.
- [ ] Run build, formatter, owner and legacy regression tests, authorization/contract tests, SQL rehearsal and isolated Compose smoke. Record actual results.
- [ ] On approved sanitized data, audit schema, triggers, external writers, sequences and language import; verify counts/hashes and restore.
- [ ] Obtain explicit cutover approval; freeze/drain legacy writes, reconcile final delta, switch once and verify single writer. No production activation in this draft.

## Rollback

Before activation, revert code/configuration. After owner writes, freeze both sides and reconcile changes before restoring legacy routing; never overwrite newer session hashes with stale backups.

## Current evidence

PR #107 provides owner persistence and synthetic SQL rehearsal. PR #108 confirms 06B remains outstanding. Identity.Api Program.cs currently registers only migration foundation and optional internal probes; DependencyInjection.cs deliberately reports unhealthy readiness. No runtime code has been changed by this tracking commit.
