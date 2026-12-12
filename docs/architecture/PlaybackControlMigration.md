# Playback controls, phase 16

The active bot delegates to five Playback Core use cases. Each exposes one public `ExecuteAsync` method. Discord text commands, slash routing, reactions and the mobile bridge continue to use the existing bot interfaces. No second Discord host starts.

| Operation | Use case | Voice and ownership | Storage |
| --- | --- | --- | --- |
| NowPlaying | GetCurrentTrackUseCase | Read the live player and verify the generation and attempt | No database access |
| Volume without a value | GetVolumeUseCase | Read the live volume without a voice check or reservation | No database access |
| Pause and Resume | PausePlaybackUseCase and ResumePlaybackUseCase | Same voice channel, validated binding, exclusive reservation and current track | Save position, pause flag and matching mobile event |
| Volume with a value | SetVolumeUseCase | Same voice channel, validated binding and exclusive reservation. Accept 0–200 percent without requiring a track | Remember the acknowledged output and save its percentage |

## Ownership and failures

The composition root exposes the phase 15 singleton store and registry to the new operations. The executor checks the channel again after validation. It holds the reservation through the transport and database gates and releases it on every exit. Pause and Resume check the track identity again after transport and after waiting for the mutation gate.

A failed transport leaves storage untouched. A confirmed change followed by a failed or cancelled save returns a localized warning. The mobile bridge receives a successful result with warning text. The bot never repeats the transport to repair storage. The existing playback repository still owns mobile event publication.

## Boundaries and rollout

The v1 snapshot DTO and host mapper exclude local identity tokens and SDK data. A failed read cannot produce an empty successful snapshot. No HTTP endpoint or public mobile contract changes here. The standalone host still needs authorization and runtime ownership before exposing a route.

The Discord adapters remain compiled in the active bot until the single-host switch. The persisted current-track reader still supports queue, repeat and recovery. NowPlaying uses the live player only. Phase 17 [position controls](PlaybackPositionMigration.md) implement the previously skipped MobileSeek cases.

Run the Playback command routing, adapter, use case, presentation and snapshot contract tests. Before rollout, check live Discord, reactions and mobile controls against an isolated Lavalink player. For rollback, revert this phase's delegations and registrations together and retain the phase 15 store and one token owner.
