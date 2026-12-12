# Playback position controls, phase 17

The active bot delegates to four use cases. Discord text and slash routes still share one handler path. Mobile Seek continues through the durable command dispatcher. The standalone host remains inactive.

| Command | Input | Target |
| --- | --- | --- |
| Seek | Nonnegative integer seconds, mm:ss or hh:mm:ss | Absolute position strictly before the end |
| Forward | Nonnegative integer seconds | Add to the observed position and cap at duration minus one millisecond |
| Rewind | Nonnegative integer seconds | Subtract from the observed position and clamp inside the playable range |
| Restart | No argument | Zero, with the same playback attempt and pause state |

Only relative changes carry the localized adjustment notice. Each time field after a colon must be below 60. The total must fit a signed 32-bit second count. Live streams, tracks without seek support, nonpositive durations and unresolved filter changes block dispatch.

## Ownership and persistence

- The API and bot dispatcher require a nonempty expectedPlaybackOperationId for mobile Seek. The Discord route resolves the current attempt under the control reservation. Repeating the same source can produce a new attempt on the same queue item.
- The phase 15 store captures the attempt and queue item under the same guild lock. The position controller verifies the occurrence before dispatch, after the SDK returns and at the database gate. The phase 16 executor checks the current session, caller voice channel and track binding.
- A confirmed seek saves its target and original pause state with the PlaybackPositionChanged event. A stale operation cannot write through the mutation gate. An unconfirmed save after remote success produces a localized warning without replaying the transport.
- The live SDK call and database transaction remain separate. The tests use controlled player and storage doubles. Before rollout, check paused and playing seeks in an isolated Discord guild with Lavalink and confirm the mobile event and track identity.

## Verification and rollback

Run MobileSeekCommandTests, PlaybackPositionTests, PlaybackControlAdapterTests, PlaybackCommandRoutingTests and PlaybackPresentationTests alongside both solution builds. The former mobile placeholders now exercise same-source replacement, unsupported tracks and pause preservation.

To roll back, restore the previous position delegations, adapters and registrations together. Retain the existing session store, player registry and single Discord owner. No database or mobile payload migration is required.

Phase 18 covers audio effects, preset permissions and recovery.
