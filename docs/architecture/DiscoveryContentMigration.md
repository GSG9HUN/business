# Discovery content (phase 13)

Parent integration commit `57f5bc0bd7ac13331b8003d4c8420165d8aa31df` includes phase 12. Both API and bot use the same favorite operations. All routing switches remain off by default.

## Data flow

- Public guild, premium and user checks run before snapshot reads. The transitional `LegacyCurrentTrackReader` projects only the encoded current track without creating state. `SaveCurrentFavoriteUseCase` compares the displayed URI with that one snapshot. A mismatch returns HTTP 409. This is snapshot semantics, with no distributed lock spanning Playback and Discovery.
- Discord reads the current player or resolves an explicit query. Playback retains the player, Discord pagination, voice checks, guild autoplay setting, duplicate exclusions, chain limit and atomic queue insertion. Automatic radio lookup has a three-second budget. The normal track-ended path checks for a manual append again after lookup.
- Discovery has no Playback database connection or callback. Its two provider interfaces use one authenticated REST adapter with bounded reads. Requests carry the playable encoding for lyrics or the source and identifier for radio. The host keeps the encoded candidates internal.
- Favorite identity is the uppercase SHA-256 digest of the original UTF-8 source name, a colon and the source identifier. The unique key also includes the owner. Duplicate saves return the original encoding and metadata. Stable ID order, ten-item pages and separate mobile and Discord out-of-range behavior are retained.

## Isolated rehearsal

1. Start with a disposable `discovery_db` and restricted runtime login as described in [phase 12](DiscoverySearchMigration.md). Apply `001_search_picker.sql` once followed by `002_favorites.sql` as the migration owner. Version 2 creates an empty favorite table and grants only the required runtime operations. It does not import live data.
2. On Discovery, set `DiscoveryContent__Enabled=true`, `InternalAuth__Enabled=true`, independent caller keys for `mobile-gateway` and `playback`, `ConnectionStrings__Discovery` and the read-only Lavalink settings. Use a private test origin. Readiness remains closed pending phase 14.
3. On both clients set the private HTTPS origin in `InternalClients__discovery__BaseAddress` and each caller's matching key in `InternalClients__discovery__Key`. Set `DiscoveryContent__RemoteEnabled=true` only with the legacy writer fenced. Search and picker still have their independent switches. Verify local and remote behavior on isolated fixtures.
4. Under `/internal/v1`, POST `lyrics` and `recommendations` receive track data in JSON. GET or POST `me/favorites` lists or saves. POST `me/favorites/current` checks source identity. GET or DELETE `me/favorites/{id}` resolves or removes an owned item. Only the signed subject determines the user. Only Playback may request radio without a subject. Never log the body, credentials or encoded tracks.
5. For rollback before writes, stop the remote writer and restore both local routes. After writes, freeze both sides, reconcile additions, deletions, IDs, timestamps and sequence watermarks and verify parity before restarting one writer. Never fail over a timed-out save to the other database.

## Remaining work

- [ ] **14** Follow the [Discovery transfer runbook](../../deploy/migrations/discovery/README.md) on an approved restored staging backup. Exercise real Discord, mobile and provider flows and collect reverse parity evidence before live traffic.
- [x] **15–17** Extract session ownership, transport, playback controls and [position changes](PlaybackPositionMigration.md). Implement the three MobileSeek scenarios.
- [ ] **18** Extract audio effects and preset handling.
- [ ] **19–23** Move queue reads, history, atomic mutations, play/play-next, repeat, track end, skip, voice lifecycle, recovery and autoplay. Replace the legacy snapshot reader with the Playback owner.
- [ ] **24–26** Finish durable commands, realtime events, Discord presentation and utilities. Rehearse the Playback database switch and single Discord session owner.
- [ ] **27–28** Complete MobileGateway REST and SignalR routing, compare public contracts, retire legacy adapters and finish release builds, deployments and rollback checks.
- [ ] Confirm the [Identity activation steps](IdentityOwnerCutover.md), entitlement freshness decision and [Playlists staging evidence](../../deploy/migrations/playlists/STAGING.md) before release. CI on disposable fixtures covers a subset of those checks.
