# Playback owner cutover, phase 26

The scripts operate on PostgreSQL 16. The owner database is `playback_db`. The current bot executable supplies the remaining Discord SDK and EF adapters to `PlaybackOwnerHost` in the same process. Its owner mode starts one Discord client, recovery loop, command worker and authenticated internal API. The standalone foundation image remains a probe and command bridge. Use the owner Compose file to run the combined process.

## Rehearsal

Use a fresh project name and disposable password. From the repository root run

```bash
export PLAYBACK_FIXTURE_PASSWORD="$(openssl rand -hex 24)"
docker compose -p playback-test -f deploy/compose.playback-rehearsal.yaml run --rm transfer
docker compose -p playback-test -f deploy/compose.playback-rehearsal.yaml down -v
```

The disposable cluster exercises a started command blocking the drain, a changed row blocking activation, role isolation, an in-flight start, a playing occurrence, sequence floors, premium expiry and restore of the pre-drain backup. The integration test PlaybackOwnerTests runs HTTP against the restricted database login across a server restart. It substitutes Discord permissions. Neither exercise makes live Discord or Lavalink calls.

## Prepare

- Apply the legacy migration through `20261213090000_AddPlaybackOutbox`. Keep Identity, Playlists and Discovery in remote mode. Deploy the Identity service-only entitlement route first. No additional Identity data is copied into the owner. Premium grants expire within 60 seconds. A failed initial refresh blocks startup.
- Provision a separate database owned by a migration account and a dedicated login `playback_runtime` with no inherited memberships or administrative grants. Restrict its network access to this database. Use distinct legacy bot and gateway logins with no table ownership. Remove public CONNECT on the source after granting access to the intended source roles. Preserve the source role grants and take a tested cluster backup.
- On a protected migration client configure libpq service names in LEGACY_DB and PLAYBACK_DB (for example `service=playback_admin`), a protected PGPASSFILE, BOT_ROLE, GATEWAY_ROLE and an empty private ARTIFACTS directory. Dumps, inventory and CSV files include private data. Never commit or log them. Run `bash cutover.sh prepare` from this directory. Verify the backup by restoring into another isolated database. Review inventory-before.txt.

## Switch

1. Block new mobile submissions, scheduled jobs and Discord commands. Let the old worker drain. For every Started command reconcile prior side effects against remote owners, including playlist receipts. Never replay a command with an unknown result. Record the settled result through the existing completion or interruption path. Stop the old gateway, bot and any remaining writers. Confirm the old Discord session is disconnected.
2. Run `bash cutover.sh freeze`. This takes exclusive locks, rejects unresolved commands and invalid stream or attempt references, and revokes source access from both runtime roles. The legacy gateway retains only the guild columns needed for its Identity projection. Inspect inventory-final.txt. Keep all other writers stopped.
3. Run `bash cutover.sh transfer`. A full frozen snapshot includes drain-time inserts, changes and deletes. Inspect delta.txt and the final inventory. The tool compares deterministic hashes of all 13 tables, excluding Identity premium fields, and restores four high-water marks. Keep the final export and role backup. On any failure keep writers stopped, repair the issue and repeat with a clean target.
4. Configure `deploy/compose.playback-owner.yaml` on a dedicated test network with existing Lavalink and the three private owners. Supply PLAYBACK_SERVICE_NETWORK, PLAYBACK_ADMIN_PASSWORD, PLAYBACK_HOST_ENV and PLAYBACK_GATEWAY_ENV. The host file needs ConnectionStrings__Playback (Host=playback-db, Database=playback_db, Username=playback_runtime), Discord and Lavalink settings, MUSIC_JOIN_DEADLINE and MUSIC_LEAVE_DEADLINE (positive TimeSpan values), InternalAuth__Callers__mobile-gateway and InternalClients settings for identity, discovery, playlists and mobile-playlists. The two playlist callers use the same origin and distinct keys. Use the [phase 27 gateway configuration](#mobile-gateway-phase-27) for the gateway profile.
5. Run `bash cutover.sh activate` once. Launch the owner profile alone, verify readiness and check the recovery logs before enabling the gateway profile. The dedicated lease is checked every two seconds. It coordinates owners connected to this database. It cannot fence an older installation using another database. Never perform a rolling overlap. On lease loss verify that the old process has stopped before replacement.
6. Verify historical command IDs, the same queue item and attempt IDs, volume, repeat, presets, persistent voice, playlist snapshots, current track discovery, REST and SignalR reconnect. In a dedicated guild restart during playback and inspect Lavalink session evidence and Discord connections. Verify that pending starts settle once, the position recovers, and a second process is refused. Reopen traffic only after these checks pass. The repeat emoji limitation from phase 25 remains separate.

## Recovery

Before activation leave the owner stopped. Restore the recorded legacy grants and restart a single old writer against the still-current source after verifying its state. Remove the freeze marker only as part of this verified rollback. After activation prefer a forward repair. To suspend a running owner, block submissions and stop it, set playback_cutover.activated to false with the migration account and verify the advisory lock is free. Preserve both databases and reconcile all newer commands, starts and outbox versions before considering a separately rehearsed reverse transfer. The scripts intentionally refuse to reactivate an already used target.

## Mobile gateway, phase 27

Deploy the updated Playback owner before switching traffic. The new gateway requires the private track metadata, effect and queue capture routes. Keep all four owners on the service network. The gateway profile sets `Gateway__Enabled=true` and `InternalClients__Enabled=true` and binds only `127.0.0.1:5281`. Terminate TLS at the existing public proxy and forward WebSocket upgrades for `/hubs/mobile`. Exclude query strings from access logs.

Prepare a dedicated PLAYBACK_GATEWAY_ENV file with these settings.

- Set APP_AUTH_SIGNING_KEY, APP_AUTH_ISSUER, APP_AUTH_AUDIENCE and DISCORD_OAUTH_ANDROID_REDIRECT_URI to the current mobile values. Keep the Discord OAuth secret in Identity.
- For each of identity, playback, playlists and discovery, set `InternalClients__<owner>__BaseAddress` to the private origin and `InternalClients__<owner>__Key` to its own base64 key matching the owner's `InternalAuth__Callers__mobile-gateway`. Require HTTPS outside isolated rehearsals. Plain HTTP in a private rehearsal requires `InternalClients__AllowInsecureHttp=true`.
- Match the current `MusicSearch__Providers__<provider>__CanEnqueue` switches. Keep database credentials, bot tokens and Lavalink credentials out of this file.

Run the owner and gateway profiles with the same project name. Check process readiness on /health/ready and Playback reachability on /api/status. Verify the OAuth redirect and exchange, guild entitlement, queue occurrence IDs, playlist editing and command receipt with an unchanged mobile client. Disconnect Discovery and check that the queue still loads. Restart only the gateway, rejoin a guild and verify the playback, queue and presence snapshots. Subscription state is local to each process. After a successful publish the consumer advances its local version. On restart or a missing version it fetches fresh snapshots and checks the outbox head again before publishing.

For rollback stop the gateway profile and return the proxy to a compatible image using the same four owners. Keep source writers frozen. Never restart a legacy adapter that can write migrated tables. The API project temporarily links the public contracts and routes for baseline verification until phase 28.
