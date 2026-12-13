# Playback commands and realtime delivery, phase 24

The active bot still owns the single Discord connection and the command worker. Playback.Core owns the command lifecycle and status ports. Playback.Persistence owns their PostgreSQL implementations. The current bot supplies Discord SDK handlers and the shared guild entity until the host and database switch. The API still supplies authenticated public routes, membership storage and snapshot readers.

## Rollout

1. Apply the additive BotDbContext migration 20261213090000_AddPlaybackOutbox before starting updated writers. The stream tables are SQL-only. Both hosts must see the same command table and stream heads. Keep the existing worker count at one.
2. Upgrade the writers before enabling the new gateway consumer. Older writers only send notifications and cannot advance the outbox. Restart gateway connections after the upgrade to force a fresh snapshot. During rollback, the four old notifications still carry the original payloads.
3. By default the API calls the Playback bridge in process. To rehearse the private HTTP path, set PlaybackCommands__Enabled on Playback.Host with ConnectionStrings__Playback pointing to the same database, InternalAuth__Enabled and a dedicated InternalAuth__Callers__mobile-gateway key. The host exposes no Discord worker. Keep the service private.
4. Configure the matching InternalClients__playback__BaseAddress and InternalClients__playback__Key in the API, then enable PlaybackCommands__Enabled there. Use HTTPS and a distinct random credential per destination. Remote failures surface to the caller. There is no second local submission. Before production activation verify live guild permissions, JWT expiry, the existing mobile client and Discord/Lavalink in an isolated environment.

## Commands

The gateway validates membership and premium. Signed guild and user claims bind a submission, user-only delegation binds a status read and only the service credential may poll events. The worker keeps the existing 18 dispatch cases, including guild_settings. Unsupported operations still fail with UnsupportedCommandType. Command results record Discord delivery independently.

The public response is HTTP 202 with Location /api/commands/{id}. An optional Idempotency-Key of 1–128 characters is scoped to the mobile gateway, guild, actor and operation. The internal HTTP client supplies a fresh key for unkeyed calls. A transaction-scoped lock protects the deterministic command ID. The original stored JSON is compared structurally on retries. Different input under the same scope returns 409. Retain the command row for the full retry window. Unkeyed public requests have no cross-request deduplication guarantee.

## Delivery and recovery

- Updates to the queue, playback state, guild bot status and command transitions append events inside the existing local transaction. The per-guild head row orders commits. Keep 1,024 events per guild and read up to 128 at a time. Command events contain the state at transition time and omit the request payload.
- Each gateway polls its own active guilds every three seconds and on LISTEN hints. One reader per guild advances the in-memory cursor after successful publication. A shared sent flag would hide events from other gateway instances. Delivery can repeat after partial fanout. Ignore previously handled versions and event IDs. Check Identity on join and before fanout, including command progress.
- Join, reconnect and version gaps trigger authoritative playback, queue and voice snapshots. Check the head again before publishing the buffered snapshots. Discard a racing read and retry. After reconnect, query command status by its original ID, including commands older than the retained event window. No database transaction spans a network request.
- To roll back, pause submissions and drain pending work. Revert gateway routing before stopping the private endpoint. Restore the previous gateway before reverting writers. Keep the additive tables and command history. Never replay a Started command on an unknown outcome. Mark it interrupted unless a committed playlist receipt or remote settlement proves its result. Reconcile unresolved playlist writes before cutover.
