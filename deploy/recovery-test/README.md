# Playback recovery verification

A running v2 database needs a coordinated upgrade.
Back up playback_db, stop every old Playback instance and drain all previous Lavalink sessions before enabling the first fenced writer.
For a v2 Compose installation with the repository mounted as in docker-compose.yaml, run the following once.

```sh
docker compose stop playback
docker compose exec -T playback-db psql -X -U postgres -d playback_db -v ON_ERROR_STOP=1 -1 -f /migration/003_lavalink_owner.sql -f /migration/004_command_origin.sql -f /migration/005_operation_origin.sql
docker compose up -d --build playback
```

New database volumes apply the migrations automatically. For a v3 database apply 004 and 005, or just 005 for v4, with Playback stopped. Do not mix writer versions.
Keep a dedicated, stable origin per node and a single authoritative PostgreSQL primary.
A node switch waits for positive confirmation that the old session no longer exists.
If the old origin cannot answer, the standard single-host deployment can also prove JVM termination using a local lock.
Do not delete the ownership row or any guard files to bypass the check.

## Single-host failover

Run both dedicated Lavalink instances and Playback on the same Linux Docker engine. Use the supplied
local named volumes, dedicated to this stack. Never share them between nodes, clone them,
replace them while running or use NFS. Each JVM holds an exclusive kernel lock for its lifetime.
Playback binds the PostgreSQL owner epoch to the JVM incarnation. After a node change, if REST
cannot prove the old session is gone, Playback verifies the new empty session and checks the owner
again before requesting termination of the old JVM. The replacement waits for lock release or a
different lock-holding incarnation. A timeout alone cannot promote the replacement.

The guard can terminate the entire dedicated Lavalink process, affecting all guilds on that node.
Docker restarts it as a spare. Do not connect unrelated bots to these nodes.
A suspended JVM, missing evidence, an inaccessible volume or a lost database lease can still delay recovery.
External nodes retain the REST-only proof path. The isolated relay below disables the local guard in Playback.

For the first upgrade from schema 3, drain active playback and stop the old Playback service,
then rebuild both nodes and Playback together. This does not require another SQL migration.
Keep the same Compose project name and any existing local override flags for every command.

```sh
docker compose stop playback
docker compose up -d --build
docker compose ps
```

If a previous unguarded node is offline during rollout, restore its endpoint to verify the old session first.
For a local interoperability test with a Linux JDK 17+ and .NET 10 SDK, run
`sh deploy/local/test-lavalink-fence.sh`. This uses isolated test JVMs, never the deployed nodes.

## Live failover drill

Use only a dedicated test stack with the normal configuration, without the resume relay.
Play a long seekable song. Confirm that Primary is the owner and record the epoch.

```sh
docker compose exec -T playback-db psql -U postgres -d playback_db -c 'SELECT epoch,origin FROM public.lavalink_owner'
docker compose stop lavalink
docker compose logs --tail=100 playback
docker compose exec -T playback-db psql -U postgres -d playback_db -c 'SELECT epoch,origin FROM public.lavalink_owner'
docker compose start lavalink
```

Wait for the reconnect cycle before the second query. Expect one owner at lavalink-backup,
a higher epoch and one audible player, with queue, position, volume and effects restored.
Check pause/resume and skip. Bringing the old process back must not trigger a second player.

## Live session resume test

Use an isolated stack, its own database volumes, test bot and guild, with no other Playback instance using those credentials.
Never run this relay in production. It interrupts the control socket and handles unencrypted voice credentials in memory.
Run from the root using a POSIX shell. Keep the same Compose project and override throughout the test.

```sh
docker compose -f docker-compose.yaml -f deploy/recovery-test/compose.yaml up -d --build
# Play one long seekable song at normal speed for at least 30 seconds with at least 90 seconds remaining.
# Keep the guild quiet and the bot connected. Substitute your numeric guild id.
sh deploy/recovery-test/check.sh GUILD_ID
```

The check requires a resumed ready event, unchanged session and Discord voice identity, advancing position, and unchanged queue and relevant outbox versions. A pass cannot detect a short audible glitch.
The relay is the stored node origin. Keep this isolated database separate from regular deployments.

## Observability

Collect the System.Diagnostics.Metrics meter `MelodiasMario.Playback.Recovery` on Playback.
For example, attach `dotnet-counters monitor --process-id PID --counters MelodiasMario.Playback.Recovery` to a local process.

* `playback.recovery.operations` and `playback.recovery.duration` (seconds) use action and outcome.
  Session resume and node migration end at ownership publication. Player restore ends at a later successful inspection.
  Player reuse is counted once per observed generation and connection, including the first successful inspection.
  Full recovery includes a join and queue reconciliation. These stage durations can overlap.
* `playback.recovery.db.commands` counts attempted asynchronous EF commands within guild reconciliation by guild.id and operation.
  SELECT counts as read. SaveChanges and other statements count as write. These are command counts, not rows.
  Direct Npgsql, the lease heartbeat, command workers and the global pending-start scan are outside this scope.
  Limit guild label retention in the collector for large fleets.
* Compare equal-length intervals for the same active guilds and traffic. Normal position writes are coalesced for 15 seconds,
  plus scheduling or persistence delay. Pauses, changed attempts and large jumps bypass that interval.
