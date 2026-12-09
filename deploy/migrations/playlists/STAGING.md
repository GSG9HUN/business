# Phase 11D · Staging cutover and reverse reconciliation

Run this procedure on a restored, isolated copy first. Keep both production clients on the legacy route. The automated fixture uses synthetic data. A green run does not approve the production entitlement window, validate live voice, or authorize a deployment.

## Before changing routes

1. Record the build SHA, source and destination database identities, backup and restore evidence, operators, timestamps and rollback owner. Use PostgreSQL 16 clients, private directories, trusted connection service files and separate migration credentials. Keep secrets and exported user data out of logs and Git.
2. Freeze incoming playlist mutations on both clients. Let Playback finish pending commands and settle interrupted writes. Stop the legacy API and bot writers, fence their database write access and check for remaining sessions. Keep that fence in place throughout remote operation. SQL locks only protect an individual transaction.
3. Save a consistent forward export. Set `M` to the absolute path of this migration directory. Use a new empty directory for each export and archive its checksum file independently with the migration record. Keep the **original** forward bundle unchanged until the rollback window closes. If an earlier rehearsal lacks checksums, verify it against the original trusted transfer record or make a fresh frozen copy.
4. On the prepared version 2 target, import as migration owner. Compare every owning guild with Identity while guild changes are frozen. The audit connections need read access to their own inventory only. Reconcile missing guilds explicitly. Never create an entitlement just to pass the check.

```sh
umask 077
mkdir forward
(cd forward && sh "$M/bundle.sh" forward service=legacy_export)
(cd forward && sha256sum -c SHA256SUMS && psql -X service=playlist_migrator -f "$M/cutover.sql")
sh "$M/verify-guilds.sh" service=playlist_audit service=identity_audit
```

The forward reader needs SELECT on both ID sequences, including their unconsumed restart values. Verify signed copy reads before starting a writer. Stop the verifier, refresh runtime grants and check that no other role can write across the database boundary.

## Staging readiness

Use the caller keys and origins in the [routing guide](README.md). Supply settings through deployment secrets. The Compose overlay is a disposable fixture with synthetic credentials and low limits.

| Setting | Staging value |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | `Staging` |
| `PlaylistOwner__StagingWrites` | `true` on the owner only |
| `PlaylistOwner__VerifyCopy`, `PlaylistOwner__RehearseWrites` | Both off |
| `PlaylistOwner__AdmissionSeconds` | Explicit 1–5 second test window |
| `PlaylistOptions__MaxPlaylistsPerGuild`, `PlaylistOptions__MaxTracksPerPlaylist`, `PlaylistOptions__MaxImportedTracks` | Explicit positive values matching the source |
| `InternalAuth__Enabled` | `true`, with three distinct caller keys |
| `InternalClients__identity` | Identity HTTPS origin and dedicated Playlists signing key |
| `ConnectionStrings__Playlists` | Restricted `playlist_runtime` login on `playlist_db` |

Require HTTP 200 from both `/health/live` and `/health/ready`. Readiness checks the runtime role, migration versions, required table and sequence privileges, Identity readiness and a signed internal probe. A missing dependency returns 503 while liveness remains available. Readiness is an operational signal. It does not fence an old writer or check business data. Keep traffic isolated until the inventory, access and routing checks pass. The skeleton, copy verifier and ordinary rehearsal still report unready.

Start both staging clients with `PlaylistOwner__RemoteEnabled=true` and the snapshot-only switch off. Keep normal traffic frozen during acceptance. Use test guilds and record actual results with redacted correlation IDs.

| Exercise | Required result |
| --- | --- |
| Text and slash commands | Create, list, rename, view, add, remove, import, load and confirmed deletion agree. Cancelled deletion leaves the list intact. |
| Mobile | Check list/detail, artwork set/clear, queue save and retry, import, load and edits. Deny a different guild, a non-member and expired premium. |
| Revocation | Remove membership after enqueue and before dispatch. Confirm the queued operation cannot write. Record observed freshness against the selected window. |
| Voice outage | During real playback stop Playlists. Pause and Skip still work. Load cannot enqueue. Import cannot use legacy storage. Restart and verify eventual command settlement. |
| Restart and isolation | Verify order, duplicate tracks, artwork, limits and receipts after restart. Check that the legacy catalog stayed frozen and runtime credentials cannot access another database. |
| Reverse rehearsal | Run the procedure below on the restored copy, including independent parity and a fresh ID allocation. |

Stop on any mismatch. Record failures and keep the affected routes frozen. Production still requires a reviewed activation mode, agreed freshness and clock policy, real credentials, verified backups and completed staging evidence.

## Reverse after owner writes

1. Freeze both clients again. Drain all playlist commands while the owner is reachable. Keep Playback history, including failed commands. If settlement is unavailable, restore the owner first. Stop every writer and block delayed delivery. Back up both databases. Retain the owner database and its closed command IDs.
2. As database administrator run `ALTER ROLE playlist_runtime NOLOGIN` on the isolated owner cluster. Drain existing sessions and fence any other writer credentials. The export refuses an enabled runtime login or remaining runtime sessions. Keep the fence after switching back.
3. Export the frozen owner into a fresh directory. Confirm the source identity and compare both checksum files to the independently retained records before applying. Checksums detect transfer changes. The operator must verify provenance and keep both sources frozen.
4. Use a migration login on the **intended frozen legacy target** with table locks, read/write access to the affected tables and ownership of the ID sequences. Run the default dry run first, preferably on a restored clone. It takes the same exclusive locks and executes the same reconciliation as apply, then rolls back. Budget downtime for the full scan. Review deletion counts and the manifest against expected changes.

```sh
mkdir reverse
(cd reverse && sh "$M/bundle.sh" reverse service=playlist_migrator)
cp -R forward reverse/baseline
(cd reverse && sh "$M/bundle.sh" check service=legacy_restore)
```

The target must still match the forward catalog and receipts, or already match the owner exactly. Drift, incomplete data, unexpected dependencies, missing guilds, inconsistent command history or unsettled work block reconciliation. Investigate rather than replacing the baseline. Successful receipts require matching Done commands. Closed IDs require matching Failed commands and remain archived in the owner export. Never replay those IDs. Only the saved count is restored on Playback rows. Status, payload and notification history stay with Playback.

5. After reviewing the dry run and verifying backups, explicitly supply the exact legacy database name for commit. Run the independent comparison with the same client encoding and collation. Compare sequence watermarks too. A higher legacy watermark is safe.

```sh
(cd reverse && sh "$M/bundle.sh" apply service=legacy_restore "$LEGACY_DATABASE_NAME")
mkdir verified
(cd verified && sh "$M/bundle.sh" forward service=legacy_export)
for file in playlists tracks snapshots commands; do
    cmp "reverse/$file.csv" "verified/$file.csv" || exit 1
done
```

6. Keep traffic frozen until parity is confirmed. Disable both remote switches on both clients, restore only the legacy writer permissions and restart both hosts. Verify reads and a controlled write before reopening traffic. If comparison fails, keep both writers fenced and reconcile from the backups. Never re-enable the old owner against a diverged legacy database.
