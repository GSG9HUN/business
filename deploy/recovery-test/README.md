# Playback recovery verification

Apply patches 01 to 09 in order. A running v2 database needs a coordinated upgrade.
Back up playback_db, stop every old Playback instance and drain all previous Lavalink sessions before enabling the first fenced writer.
For a v2 Compose installation with the repository mounted as in docker-compose.yaml, run the following once.

```sh
docker compose stop playback
docker compose exec -T playback-db psql -X -U postgres -d playback_db -v ON_ERROR_STOP=1 -1 -f /migration/003_lavalink_owner.sql
docker compose up -d --build playback
```

New database volumes apply the migration automatically. Do not mix v2 and v3 writers.
Keep a dedicated, stable origin per node and a single authoritative PostgreSQL primary.
A node switch waits for positive confirmation that the old session no longer exists.
If the old origin cannot answer, recovery waits. Do not delete the ownership row to bypass the check.

## Live test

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
