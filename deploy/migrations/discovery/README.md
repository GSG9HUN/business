# Discovery database transfer and rollback (phase 14)

This is the staging procedure for the combined favorite and picker writer. The older picker-only scripts are for isolated phase 12 experiments. Never combine their output with this transfer. Keep `guild_music_settings`, queue data and autoplay in Playback.

## Automated rehearsal

From the repository root run `bash deploy/migrations/discovery/rehearse-fixture.sh`. This creates an isolated Compose project with PostgreSQL 16, Discovery, a GET-only REST fixture and a .NET client probe. No ports are published. The script destroys only its disposable project on exit. Expected failures include checksum corruption, wrong-role access, inactive grants, replay after writes and legacy drift. Never run the fixture scripts against live data.

The probe uses the real transitional API routes, signed HTTP clients, Discord command services and the actual Discovery process. Authentication at the public edge, the playback snapshot, Discord objects and Lavalink are simulated. Test the real integrations separately. MobileGateway owns the public route definitions, query validation and search JSON records. The API compiles those files until the public host switch in phase 27. The standalone gateway remains inactive.

## Before staging

1. Record source and target names, release SHA, complete grants, active writers, triggers, role memberships and backup/restore evidence. Use an approved sanitized restore first. Use PostgreSQL 16 clients, trusted service profiles and separate application, migration and export roles. Keep database credentials out of the command line.
2. Provision an empty `discovery_db` with a separate migration owner and a restricted `discovery_runtime` login. Remove PUBLIC connect grants on the target and make sure legacy logins cannot connect there. Block the runtime login from other databases through the database access policy. Check effective permissions in both directions. No role should inherit the migration owner.
3. Set `M` to this directory's absolute path. Apply `001_search_picker.sql`, `002_favorites.sql`, then `003_cutover.sql` once as the migration owner using `psql -X -v ON_ERROR_STOP=1`. On an empty version 2 target apply only 003. Keep the Discovery host stopped. Version 3 revokes writer access until a complete import.
4. Drain and stop every legacy writer including API, bot, workers and jobs. Run the following for **each** affected application login using the actual legacy database name and role. Keep privileged jobs stopped separately. Verify that role switching cannot restore access. The fence changes only favorite and picker permissions, including the favorite sequence. It refuses owners, active sessions and retained writes. Do not reuse a privileged application login.

```sh
psql -X service=legacy_migrator -v target="$LEGACY_DB" -v writer="$APP_ROLE" -f "$M/fence-legacy.sql"
```

## Transfer

Use an empty private directory with enough disk space for both bundles and verification copies. Set `TMPDIR` to protected storage. The files contain personal data and encoded tracks. Retain the original bundle unchanged for rollback. Record each SHA-256 digest independently, verify the recorded value after transfer and discard partial output on any failure. A checksum stored only beside its own files is insufficient.

```sh
umask 077
forward=$(sh "$M/transfer.sh" export service=legacy_export original)
sh "$M/transfer.sh" import service=discovery_migrator original "$forward"
```

The export role needs read access to both tables and the identity sequence. A repeatable-read snapshot requires an external writer freeze because sequence advancement is independent of MVCC. The manifest binds both files to a source database and transfer UUID. The importer validates keys, counts, both directions of row equality and sequence high water, including reserved gaps. It grants the restricted runtime permissions in the same transaction. An identical replay is allowed before changes. A different transfer, a nonempty first target, drift or a previously frozen owner requires review. Keep the old writer fenced.

## Staging routes

- Use `ASPNETCORE_ENVIRONMENT=Staging`, `DiscoveryOwner__StagingWrites=true` and `InternalAuth__Enabled=true`. Assign distinct random base64 keys of at least 32 bytes to `InternalAuth__Callers__mobile-gateway` and `InternalAuth__Callers__playback`. Supply `ConnectionStrings__Discovery` for the runtime login only. No startup DDL runs.
- Set `DiscoveryProvider__BaseAddress`, `DiscoveryProvider__Password` and `DiscoveryProvider__TimeoutSeconds` (1–10). Use a separate REST instance or a proxy enforcing a dedicated key and only GET on `/v4/info`, `/v4/loadtracks`, `/v4/loadsearch` and `/v4/lyrics`. Never grant session, websocket or player access. Do not inject Playback Lavalink variables. Keep the effective search rollout policy consistent with the API. Check signed capabilities and a representative lookup before admitting clients.
- Verify `/health/live` and `/health/ready`. Readiness requires the active transfer, schema versions and runtime permissions. Provider failures affect their own requests and do not make favorites or preferences unavailable. Pause and Skip have no Discovery dependency. Playback bounds automatic lookup to three seconds and rechecks the manual queue.
- Set `DiscoveryOwner__RemoteEnabled=true` on **both** the API and bot. Supply each process only its own matching `InternalClients__discovery__Key` and private HTTPS `InternalClients__discovery__BaseAddress`. This selects all relevant routes together. Clear the phase 12/13 individual overrides. The isolated CI network alone uses plain HTTP. Verify signed mobile reads, stale URI conflicts, save/delete, Discord commands, playback continuity, provider failure and restart before accepting the switch.

## Controlled rollback

1. Stop both clients and all Discovery replicas. Drain in-flight writes, preserve new backups and keep the original legacy roles fenced. Run `freeze.sql` as the Discovery migration owner to revoke writes and clear readiness. Do not reopen an old writer on a client error.
2. Export the frozen owner, preserve its digest separately, then run the default rollback trial. Keep the original trusted forward digest. The trial uses transactional identity restart, checks exact parity and rolls back.

```sh
psql -X service=discovery_migrator -f "$M/freeze.sql"
reverse=$(sh "$M/transfer.sh" reverse service=discovery_migrator owner)
sh "$M/transfer.sh" rollback service=legacy_migrator owner "$reverse" original "$forward"
```

3. Resolve conflicts before proceeding. The script rejects unrelated exports, changed legacy rows, ID reuse, modified immutable favorites and lost picker rows. After reviewing the trial, use the same verified inputs with explicit commit.

```sh
sh "$M/transfer.sh" rollback service=legacy_migrator owner "$reverse" original "$forward" --commit
```

4. Verify row and sequence parity, role isolation and unchanged guild autoplay. Restore only the recorded legacy permissions. Clear both the combined and individual routing switches before restarting the legacy clients. Keep Discovery fenced. Retain protected evidence per the deployment retention policy. No legacy tables are dropped.

Live deployment still requires reviewed backup and restore, actual provider scope checks, mobile and voice acceptance and an approved rollback window.
