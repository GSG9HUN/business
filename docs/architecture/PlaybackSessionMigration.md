# Playback sessions and transport ownership

Phase 15 keeps the existing Discord bot as the only running playback owner. The standalone Playback host stays inactive. There is no database migration or second token session.

## Runtime boundaries

- The bot registers one `GuildPlaybackSessions` singleton. It creates one `PlaybackSessionStore` and one `LavalinkPlayerRegistry`. The legacy entry points and the connection adapter share those instances.
- Playback Core owns guild generations, control reservations, attempt correlation, pending end callbacks, recovery destinations, audio checkpoints, transport draining and the mutation gate. The filter snapshot is an opaque generic value. The store has no SDK references.
- Playback Infrastructure binds a new handle even when the SDK returns the same player object again. It owns SDK registration checks, readiness polling, track identity, REST evidence and volume restoration. The existing bot supplies node startup, filter restoration and cleanup. Discord membership and channel access stay with the bot's wrapper interfaces.
- A connection becomes visible after validation, audio restoration and a final registration check. REST evidence must still match the guild, node session, voice session and channel when it returns.

## Failure paths

1. A joining caller acquires a generation before dispatch. A competing join cannot cancel it. A deadline invalidates only the acquired generation. Cleanup waits for any late candidate and records whether dispatch occurred.
2. Leave invalidates ownership before waiting for admitted transports and mutations. Incomplete cleanup retains the player binding for retry. Successful cleanup releases only that binding. A later orphan gets its own cleanup task.
3. Event correlation checks the generation and active attempt. A pending end is delivered once, after confirmation. The SDK cannot disambiguate identical track occurrences without an operation ID.

## Verification and rollback

Run the legacy unit tests for `GuildPlaybackSessionsTests` and `PlayerConnectionTests` and both solution builds. Before rollout, run the credentialed Discord and Lavalink suite in an isolated guild with one bot. Check join, playback, reconnect, leave, audio restoration and cleanup after interruption.

For rollback, stop the active bot, wait for disconnect, deploy the previous bot build and restart one instance. Confirm the guild has one player before accepting commands. Session state is process-local.

## Next phase

Phase 16 moves NowPlaying, Pause, Resume and Volume into separate use cases. Keep the read-only volume path distinct from reserved mutations and preserve the remote-success and pending-persistence outcomes.
