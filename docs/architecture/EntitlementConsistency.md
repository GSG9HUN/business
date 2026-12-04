# Phase 03 — guild ownership and entitlement consistency

Base: 8da1f959c7d91d4cb4ecadb8bb3b69086e0064cd, merged PR #102, [successful migration CI](https://github.com/GSG9HUN/business/actions/runs/47446784066).

## Implemented transition

The two new owner ports are Identity.Core/Guilds/IGuildRepository and Playback.Core/Lifecycle/IPersistentVoiceRepository, including a Playback-owned immutable preferences record. The original IGuildDataRepository is retained as a compatibility facade. Its actual legacy EF implementation now delegates to GuildIdentityRepository and PersistentVoiceRepository, both living temporarily in DC bot.Persistence. The legacy adapter references the two independent Core projects; the new service projects never reference the legacy implementation or each other. Existing constructor, DI registration and callers are preserved. Both legacy Dockerfiles copy the two new project files before restore. No schema, transaction, audit policy, premium semantics, authentication contract or active host changes.

The existing shared GuildDataBootstrapper and GuildPremiumQuery stay in legacy persistence, because transactional callers still depend on the same EF context. They are not duplicated in a second service. The new owner-specific persistence implementations will move to their own databases when the cutover prerequisites are met. Do not start a second writer.

## Confirmed transactional dependencies

- QueueRepository.EnqueueManyAsync calls GuildDataBootstrapper.EnsureExistsAsync, counts queued items and invokes GuildPremiumQuery.IsActiveAsync on the existing context before exceeding the free queue limit. Keep the existing transaction, capacity count and batch/claim guarantees until the Playback cutover.
- RepeatListRepository checks premium before exceeding the free repeat-list limit in its existing persistence operation; retain the limit and synchronization until the Playback transaction boundary is migrated.
- PlaybackStateRepository bootstraps the guild in its write operations; MobileAppUserRepository queries known guild IDs during membership synchronization. These legacy references require an explicit compatibility bridge or local owner reference before Identity storage is separated.
- PlaylistRepository snapshot creation bootstraps the guild and reads premium inside its transaction before playlist and track limits; empty creation also bootstraps the guild.
- GuildDataRepository reads premium with the original flag/expiry predicate (null expiration is unlimited; expiration equal to now is inactive). PersistentVoiceRepository preserves preferred channels on disable and does not change premium; premium writes do not change voice preferences.
- API/Handlers/ApiUserContext.cs checks subject, membership, then active premium before accepting mobile operations. Premium denial returns 403, PremiumRequired, not premium member, no-store. Preserve the existing authorization order and public payload.
- TwentyFourSevenService uses a guild gate shared with recovery/leave and must keep it; this PR only extracts persistence responsibilities.

## Proposed entitlement semantics after separation — approval required

The authoritative Identity owner must resolve membership and current entitlement before a new protected operation is admitted. No HTTP call inside a SQL transaction. A successful response must identify the user/guild, checked-at time, entitlement expiry, and a monotonic entitlement revision once versioned owner storage exists. Admission validity must be bounded by the actual expiration and a short explicit deadline (initial proposal 5 seconds; approve before implementation). Never interpret a missing/unavailable result as premium. A free-tier operation may still use the existing free-tier path only when its required authorization is independently established. Recheck the local validity deadline before mutation and on every transaction retry; obtain a new grant outside the transaction if expired. Preserve local capacity checks atomically with the write.

This is admission-time consistency, not atomic distributed revocation. A revocation racing an already-admitted operation may not abort that operation. If strict revocation/commit atomicity is a requirement, reconsider service boundaries before cutover. No cross-database joins, distributed locks or speculative retry of Lavalink operations. A network failure must not grant premium. The current legacy in-transaction predicate is unchanged in this PR.

## Owner storage and cross-boundary relationships

Current EF model: 21 mapped entities. Target ownership:

| Table | Owner |
| --- | --- |
| guild_data (guild_id, premium flag, expiry, premium audit responsibility) | Identity |
| guild_data (24/7 flag, preferred voice/text channels) | Playback |
| guild_premium_audit, mobile_app_users, user_guilds, mobile_app_sessions, mobile_app_user_settings | Identity |
| guild_playback_state, guild_queue_item, playback_batches, playback_batch_items, guild_repeat_list_item, guild_bot_status, guild_music_control_settings, filter_preset, bot_control_commands | Playback |
| playlists, playlist_tracks | Playlists |
| favorite_track, user_music_settings | Discovery |
| guild_music_settings | Playback (autoplay_enabled). Search picker is in user_music_settings, owned by Discovery. |
| mobile_realtime_guild_memberships | Gateway realtime subscription lifecycle; preserve legacy storage until phase 24/27, choose owner and cleanup/revocation policy before Identity cutover. |

The shared updated_at_utc column cannot serve as an independent entitlement revision, since both premium and voice currently write it. New owner records need separate timestamps/revision. Do not invent a historical audit entry on ordinary premium upsert; legacy upsert does not currently insert an audit record. Audit all external/admin writers before the owner handover.

Confirmed FK/cascade dependencies from current EF configurations (not an assertion about a live database):
- guild_data → playlists, guild_playback_state, guild_queue_item, playback_batches, guild_repeat_list_item, guild_bot_status, guild_premium_audit, user_guilds: Cascade.
- playlists → playlist_tracks: Cascade.
- playback_batches → playback_batch_items: Cascade; playback state active batch and queue batch/batch item references Restrict. Keep playback batch/queue/state within one database.
- mobile_app_users → user_guilds, mobile_app_sessions, mobile_app_user_settings: Cascade.
- user_guilds composite key → mobile_realtime_guild_memberships: Cascade. Preserve revocation/cleanup across the eventual boundary.
- Playlist unique (guild_id, name) and track unique (playlist_id, order_number); queue partial unique waiting positions/state and single claimed row; repeat unique (guild_id, position); active batch partial unique per guild; session refresh token hash unique; favorite unique (user_id, track_key); retain constraints and identities in their owners.

Proposed cross-owner deletion: retain a local guild reference/read projection per dependent owner where necessary, deliver durable deletion/revocation events with stable IDs, reconcile and explicitly remove dependent records locally. No silent orphan acceptance, no automatic destructive change from a transient Discord outage. The final deletion contract, event ordering, retention, reconciliation and rollout must be approved and tested before dropping any cross-owner FK. Guild deletion integration test verifies the current cascade on a disposable PostgreSQL schema, not the future distributed deletion behavior.

## Remaining before cutover

- Complete the exact-branch caller/DI audit, including any external admin SQL, all migrations, triggers and indexes. No live database or secret access used. Inspect pg_catalog constraints/indexes, sequences and triggers in a sanitized restored database and compare with migration history. Run orphan checks and per-owner row/sequence reconciliation on that snapshot.
- Implement real membership and entitlement endpoint/client DTOs and each consumer's own port only once Identity membership storage and authorization are available (phases 05/06 before 07+). The phase-02 probe is not an entitlement check. Do not add a client that grants access based on a signed guild claim alone.
- Move the two temporary adapters to owner-specific persistence and add owner entities/migrations during respective data phases. No owner database cutover here. Preserve guild IDs as unsigned snowflakes with numeric(20,0) storage and string-safe wire mapping. Keep guild language JSON data migration separate.
- Obtain approval for admission validity/revocation semantics, deletion semantics and gateway membership ownership. Phase 00 manual runtime evidence is still unverified. These are explicit gates for behavior-changing work, not assumed accepted by merging scaffolding.

## Tests and rollback

Replaced previously empty GuildDataRepositoryTests and GuildPremiumAccessTests with executable tests for missing/disabled/expired premium, 24/7 defaults and channel retention, cross-guild isolation, premium/voice write independence, invalid preferences, membership-before-premium and denied enqueue. Added isolated PostgreSQL cascade regression test. InMemory tests do not establish transactional behavior; the PostgreSQL test checks current EF schema deletion, not live migration or all races.

The new C# uses the existing scoped editorconfig conventions. Legacy tests are included in the existing non-E2E CI; legacy Docker builds validate new Core references. Author cannot run .NET/Docker locally; CI required. Rollback: revert code/project/Docker changes together. No DB migration, no new writer, no contract change.
