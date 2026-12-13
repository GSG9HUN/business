# Playback continuation, phase 22

The bot remains the only player and event subscription owner. Discord commands, slash routing and mobile command names stay compatible. The existing API checks guild access before calling SetRepeatModeUseCase. The bot and API both use Playback.Persistence. No schema change or separate host activation is needed.

## Control and event ownership

- Previous starts the selected history occurrence. SkipTo requires direct skip permission and uses the complete ordered waiting IDs to guard its one-based selection. Both use TrackStarter under the existing guild reservation.
- Each vote belongs to a guild, session generation and ready attempt. Each current human listener gets one vote. The threshold is half the room rounded up, with a minimum of one. A departure can remove a vote or lower the threshold. Maintenance rechecks the attempt through the same skip path.
- Skip rechecks voice membership, player identity and the ready occurrence after authorization. A successful stop consumes that occurrence once and releases control before awaiting continuation. The SDK subscription only forwards Finished and LoadFailed. A competing end that already consumed the occurrence wins.
- Completion must match the persisted guild, item and operation. Only Finished marks a track played and allows repeat-one. LoadFailed can reload its stored source. After the waiting queue empties, the repository can restart an enabled canonical batch. Only Finished can request autoplay after these options run out. A final queue check handles appends during provider work or idle closure.
- Discord and durable toggles reject a conflicting mode. List toggling requires an active batch. Mobile none, one and all set the mode explicitly. Updating the flags, replacing or clearing the compatibility snapshot and publishing the event share a serializable transaction. The canonical batch retains played tracks and duplicate occurrences.

## Verification and rollback

Run PlaybackCommandRoutingTests, PlaybackContinuationTests, MusicControlSettingsTests, TrackStarterTests, QueueBatchPersistenceTests and QueueRepeatListSynchronizationTests. In a test guild check requester and DJ skip, a listener leaving during a vote, list restart, reload failure, and mobile mode changes during playback.

Before reverting, fence new commands, event delivery and background mutations. Drain active operations and reconcile the node, session generation, durable queue attempt and current track. A stop with an unknown outcome blocks new controls for that attempt until a correlated end or session recovery. Never replay an uncertain stop or start. Keep unresolved guilds fenced. Revert the bot and API together and resume with one owner.

Lavalink does not echo the operation ID. A late natural end with the same encoded track as an already started repeat remains indistinguishable at the SDK boundary. Duplicate completion of the same durable attempt is rejected.
