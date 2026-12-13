# Play and PlayNext, phase 21

The active bot owns Discord interactions, session generations and player connections. Both slash routes use the existing text handlers. The mobile play payload and response retain their previous fields. PlayNext remains a Discord command. No database or standalone host change is required.

## Request ownership

PlayTrackUseCase and PlayNextTrackUseCase share a request handler. It captures the requester and operation ID before joining, checks the guild and player generation, and registers a personal search before provider work begins. A newer search can invalidate an older one in the same guild. An empty result, a closed picker or a superseded generation cannot enqueue a track.

Discovery resolves the source using the existing local or remote content configuration. Remote loads use POST /internal/v1/playback/tracks with a signed playback subject. The gateway music-search endpoint and mobile response stay separate. Search returns at most five candidates. Direct links bypass the picker. Playlists keep their order and duplicate occurrences. The active bot decodes the selected source to retain a reloadable URI and sends both the Discord mention and the plain requester label to the queue.

## Starting an occurrence

Play appends. PlayNext holds the same control reservation across priority insertion and an idle start. The shared TrackStarter also handles saved playlist starts, favorites, queue progression, skip-to, previous and recovery.

1. Reserve control or validate the caller's reservation, then claim the occurrence within the captured session.
2. Prepare the playable track and persist its node address and session. Recheck ownership before dispatch.
3. Issue a single remote write. A timeout or caller cancellation after dispatch can still mean the track started. Use a bounded read to confirm the same attempt, occurrence and node. An identical prior encoding is ambiguous.
4. Commit a confirmed start using the independent recovery deadline. Only the idempotent database work can retry. Release a deferred track-ended callback after the commit attempt, even if persistence is pending.
5. On a failure before dispatch, release the claim. Skip only a malformed stored track. After a possible dispatch, preserve the claim for reconciliation. Unknown and StartedStatePending must never trigger an automatic resubmission.

## Verification and rollout

Run DiscoveryPlaybackRequestTests, PlaybackCommandRoutingTests, SearchPickerHandlerTests, TrackStarterTests, LoadPlaylistUseCaseTests and DiscoveryContentTests. For remote content, deploy Discovery before the bot. Both use the same compatible Lavalink node configuration. Keep existing service credentials and switches. A failed remote request has no fallback to another owner.

In a test guild, verify URL and provider search, picker replacement, PlayNext during playback, idle playlist start, mobile requester labels and paused recovery. Check that a late response leaves exactly one playing occurrence. For rollback, pause new requests, reconcile pending operations against node evidence, revert the bot first and then Discovery. Keep unresolved claims pending.
