# Queue edits and playback claims, phase 20

The active bot continues to own Discord and Lavalink. Text, slash and mobile commands all reach Playback Core through the existing adapters. The bot converts QueueTrackToEnqueue, which references Lavalink, to the SDK-independent QueueItemToEnqueue before invoking AddToQueueUseCase. The session reservation and validation around Move and Remove stay in PlaybackControlService. Slash Clear still requires confirmation.

## Observable behavior

| Operation | Contract |
| --- | --- |
| Append and PlayNext | Validate the entire encoded batch. Check the free limit of 50 waiting tracks and current premium entitlement in the write transaction. PlayNext inserts the group in request order at the front and preserves repeat chronology. |
| Clear | Mark only waiting rows skipped and exclude their corresponding canonical batch items from future repeats. Retain played and playing entries. Return the number of rows changed. |
| Move | Convert one-based Discord positions at the adapter. Mobile indices stay zero-based. Reject stale or out-of-range snapshots before writing. |
| Remove | Resolve a one-based track number in the transaction. Invalid input returns the current size. Success returns the remaining size, even if the title cannot be decoded. |
| Shuffle | Reuse the queue view and its conditional repair. Permute the observed occurrence IDs, preserving requester metadata on duplicates. Keep any newly appended suffix. Report QueueChanged if the prefix changed. |

## Storage and recovery

Playback Persistence uses the same BotDbContext, mapped entity names and PostgreSQL tables. The host supplies guild creation and entitlement checks through IQueueDbContext. The standalone host remains inactive. Queue writes, canonical changes and pg_notify run in the same serializable transaction. Notifications retain the guildId|eventName format. Move and Shuffle use temporary positions before writing the final order. Retry only database work after a known conflict and confirmed rollback or a PostgreSQL serialization abort at commit.

Only one pending start can own a guild. Repeating the same pending operation and target returns the same occurrence. A competing operation or a mismatched target is busy. A retry of a recorded completed start cannot claim the next track. Completion and release check the guild, occurrence and operation. Releasing a pending skip restores the crossed rows. Keep remote playback calls outside transaction retries.

## Verification and rollback

Run MusicQueueServiceTests, PlaybackCommandRoutingTests, QueueBatchPersistenceTests, QueueRepeatListSynchronizationTests and QueueReadIntegrationTests. Check the EF migration diff. Before rollout, exercise duplicate requests, mobile reorder and Discord clear during playback in a test guild.

For rollback, pause the queue writer and reconcile pending starts against the live Lavalink session and persisted operation ID. Complete a confirmed start or release a definitively unstarted claim. Leave uncertain starts pending until reconciled. Revert the code and resume one writer. No schema reversal is required.
