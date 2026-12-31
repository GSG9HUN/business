# Database ownership

Each service below uses a separate PostgreSQL server, storage network, volume and restricted runtime role. MobileGateway has no database connection. To read or change another service's data, use its [HTTP contract](Microservices.md). Shared Discord IDs identify the same user or guild across services without cross-database joins.

## Schema inventory

The [initialization script](../../deploy/local/init.sh) selects the SQL files by database name. The owner provisions the schema. Each application connects with its own runtime account. The versions below are the complete lists checked by the [restore test](../../tests/LocalStack/restore.sh).

| Service and SQL | Database | Runtime role | History table | Installed versions |
| --- | --- | --- | --- | --- |
| [Identity](../../deploy/migrations/identity) | `identity_db` | `identity_runtime` | `identity_schema_migrations` | 1, 2, 3 |
| [Playback](../../deploy/migrations/playback) | `playback_db` | `playback_runtime` | `playback_schema_migrations` | 1, 2, 3, 4, 5 |
| [Playlists](../../deploy/migrations/playlists) | `playlist_db` | `playlist_runtime` | `playlist_schema_migrations` | 1, 2, 3, 4, 5 |
| [Discovery](../../deploy/migrations/discovery) | `discovery_db` | `discovery_runtime` | `discovery_schema_migrations` | 1, 2, 3, 4, 5 |

### Identity

| Tables | Responsibility |
| --- | --- |
| `mobile_app_users`, `user_guilds` | Discord user profiles and guild membership with permissions. |
| `mobile_app_sessions` | Session refresh, expiry and revocation. |
| `mobile_app_user_settings`, `guild_language_preferences` | Personal preferences and the guild's bot language. |
| `guild_data`, `guild_premium_audit` | Authoritative guild premium status, expiry and change history. |

### Playback

| Tables | Responsibility |
| --- | --- |
| `guild_data` | Persistent voice preferences and a time-limited local copy of premium grants. |
| `guild_bot_status` | Connected voice channel and voice user count. |
| `guild_music_control_settings`, `guild_music_settings` | Vote skipping and DJ role in the first table, autoplay in the second. |
| `guild_playback_state` | Current item, position, pause, repeat, active batch, volume, audio effects and skip votes. |
| `filter_preset` | Named guild presets with a schema version and JSON definition. |
| `guild_queue_item` | Individual track occurrences, queue order, state and playback operation identifiers. |
| `playback_batches`, `playback_batch_items` | Batch lifetime and ordered membership for queue history and repeat. |
| `bot_control_commands` | Durable command payload, requester, state, timing and outcome. |
| `playback_streams`, `playback_outbox` | Per-guild version counter and retained events for [gateway polling](Microservices.md#command-wake-up-and-client-updates). |

**Why two tables named `guild_data`?** Identity decides entitlement. Playback owns the preferred voice and text channels and 24/7 mode. Its [premium projection](../../src/Services/Playback/MelodiasMario.Playback.Host/Owner/PremiumProjection.cs) requests grants at startup and every 15 seconds. The [Playback SQL function](../../deploy/migrations/playback/001_initial_schema.sql) caps each grant at 60 seconds from capture, or earlier if the entitlement expires. Investigate stale premium access in Identity and the refresh logs before touching Playback storage.

[PlaybackDbContext](../../src/Services/Playback/MelodiasMario.Playback.Persistence/Database/PlaybackDbContext.cs) maps the service's domain entities. The API's [PlaybackCommandDbContext](../../src/Services/Playback/MelodiasMario.Playback.Host/BotCommands/PlaybackCommandDbContext.cs) maps only the command entity in that same database. Both paths use the command repository. The [session lease](../../src/Services/Playback/MelodiasMario.Playback.Host/Owner/PlaybackLease.cs) holds a PostgreSQL advisory lock and checks the database, role, schema version and permissions on its connection.

### Playlists

| Tables | Responsibility |
| --- | --- |
| `playlists`, `playlist_tracks` | Guild catalog, artwork and ordered tracks. |
| `playlist_snapshot_receipts` | Match a retried queue snapshot request to its saved playlist. |
| `playlist_command_receipts` | Preserve the result of an `addSong` or `savePlaylist` command for recovery. |
| `playlist_closed_commands` | Reject late deliveries after a command has been closed. |

### Discovery

| Objects | Responsibility |
| --- | --- |
| `user_music_settings` | Per-user search picker preference. |
| `favorite_track` | User favorites, track keys, metadata and time added. |
| `discovery_status` (view) | Exposes installed versions to the runtime while keeping the history table private. |

## Starting or upgrading

- **New volumes** — Follow the [first-start steps](../../deploy/local/README.md#first-start-with-empty-databases). The Playback baseline already includes `audio_effects_json`, `skip_vote_count`, `skip_votes_required` and `skip_votes_updated_at_utc`. The historical EF migrations `AddAudioEffectsSnapshot` and `AddSkipVoteProjection` mentioned in older mobile instructions are unnecessary.
- **Existing service volumes** — Initialization runs once. Keep the original credentials and project name. Only installations still using the setup metadata from PR 142 need the [one-time upgrade](../../deploy/local/README.md#existing-service-volumes-from-pr-142). Back up first and skip the upgrade on databases already using the new history and view.
- **Previous shared database** — The stack starts with separate empty stores. It does not import data from that database. Keep any archive separate from the service volumes.

Use the [local stack test](../../tests/LocalStack/verify.sh) to exercise backup and restore on disposable databases. Avoid deleting persistent volumes or editing version rows to bypass a readiness failure.
