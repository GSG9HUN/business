# Phase 11 · Isolated Playlists copy and writer rehearsal

The existing API and bot remain the only production writers. Keep `PlaylistSnapshots__RemoteEnabled` off. The verification host deliberately reports 503 on readiness so it cannot receive production traffic.

## Disposable rehearsal

Run `bash deploy/migrations/playlists/rehearse-fixture.sh` from the repository root with Docker Compose. It creates a unique project, generates disposable credentials, starts PostgreSQL 16 and the actual Playlists API on a private network, and removes only that project's volumes on exit. No host ports are published. Never run the synthetic fixture or cluster initialization script on a shared server.

The rehearsal checks replay, rollback, stale copies, orphan rejection, large Discord IDs, artwork, duplicate URLs, ordering, unique constraints, local cascading deletion, retained receipts, sequence watermarks and role isolation. A signed Playback probe checks reads, wrong-guild rejection and disabled writes before and after restart.

## Phase 11B writer rehearsal

After the copy checks, the same script stops the verifier and starts the writer and Identity against separate disposable databases. The overlay supplies independent signing keys and restricted logins. The fixture injects a failing track constraint to check transaction rollback, retries concurrent commands, restarts the writer and database, and stops Identity to verify that new writes fail closed. Discard these volumes after testing.

Enable only in the isolated fixture. `PlaylistOwner__RehearseWrites=true` requires internal authentication, the runtime login and an explicit `PlaylistOwner__AdmissionSeconds` of 1–5. It cannot run alongside copy verification in the same process. Readiness stays at 503.

- Both callers sign the actor and guild. Identity checks an existing guild and its premium expiry. Mobile Gateway also needs recorded membership and active premium. Playback is responsible for checking live Discord access before delegation.
- Under `/internal/v1/guilds/{guildId}/playlists`, callers can list, create, rename, set artwork, remove a track and delete. Only Playback can submit resolved tracks, check append/import outcomes and read or save queue snapshots under the sibling `playlist-snapshots` route.
- Playback owns provider calls, immutable command payloads, retries and notifications. Reuse the same command ID on retry. A successful append/import records the ID, guild, operation and count atomically with the mutation. A matching guild and operation replay that count even after deletion. Snapshot retries also compare the ordered payload fingerprint.
- Preflight is advisory. Writes serialize per guild and repeat capacity checks. Admission is request scoped and capped at premium expiry. If it expires while waiting or writing, the transaction rolls back before a fresh Identity call. Unavailable admission returns 503. There is no fallback writer.

The five-second fixture window permits a short delay after revocation. Production still requires an agreed freshness policy and clock assumptions under [entitlement consistency](../../../docs/architecture/EntitlementConsistency.md).

## Database and access

Use a dedicated PostgreSQL cluster or equivalent network and database isolation. Provision an empty UTF-8 `playlist_db` with compatible collation, a separate migration owner and a restricted `playlist_verifier` login. Supply credentials through the deployment secret manager. Deny these roles access to legacy and Identity databases, including inherited PUBLIC access. The production runtime login and its grants are needed only at the later writer switch.

Run `001_initial_schema.sql` once as the migration owner and apply `grant_verifier.sql`. The independent SQL history follows the Identity convention. Never run legacy EF migrations or EnsureCreated here. The verification login can select playlists and tracks only. The API requires internal authentication, the dedicated Playback signing key, `PlaylistOwner__VerifyCopy=true` and `ConnectionStrings__Playlists` pointing to that login. Only signed Playback requests with a matching delegated guild may read. The caller must authorize the user first. No public endpoint is added.

There is no cross-database guild foreign key. Block export for unknown source guilds. Compare distinct guild IDs against the authoritative Identity inventory before any switch. Quarantine mismatches for reconciliation. Deny access after membership or guild removal. Retain inaccessible data until an explicit retention decision. Do not cascade deletion from a missing remote guild. Track deletion still follows local playlist deletion. Snapshot receipts may legitimately reference deleted playlists.

## Copy and verification

1. Rehearse on a restored backup with the phase 09 and 10 legacy migrations applied. Use a fresh private directory for each export. Protect CSV files as application data. Use PostgreSQL 16 psql with connection service files and no secrets in shell history.
2. Run `psql -X service=legacy_export -f /absolute/path/export.sql` in that directory. The read-only transaction captures four data sets and a count/sequence manifest. Preserve file checksums when transferring the completed export. Discard partial exports.
3. Run `psql -X service=playlist_migrator -f /absolute/path/cutover.sql` from the copied directory. This script imports data only. It never switches routes. It locks the target, validates both directions and rejects conflicting or extra rows. Replaying an identical export is safe. Missing rows may be added. For updates or deletions, use a fresh staging copy or explicitly reconcile before retrying.
4. Compare signed reads with the source by ID and name, including empty playlists. Check command IDs, retained receipts, grants and sequence watermarks. Rehearse restart and restore before proceeding.

## Remaining phase 11 work and rollback

Connect Playback, the public API and Discord to the owner, preserving command status ownership and the original mobile authorization context for queued work. Verify unavailable-service behavior for Pause, Skip, Load and Import. These steps are pending.

For the eventual switch, freeze legacy playlist writes, drain durable commands and take the final consistent export. Reconcile all changes since rehearsal, including deletions. Verify parity and copy receipts before granting the restricted `playlist_runtime` login access with `grant_runtime.sql`. Fence the legacy writer before accepting any new writes. Never retry against another database on timeout.

Before activation, stop the verifier and keep the legacy routes. After activation, freeze and export new writes, reconcile IDs, receipts and sequence watermarks in reverse, verify parity and fence the new writer before routing back. A code revert alone is insufficient.
