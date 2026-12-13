# Queue reads and history, phase 19

The active bot owns Discord interactions. The active API hosts the shared Gateway queue route. The standalone hosts remain inactive. Playback Core now owns the queue repository contract, occurrence models and three command use cases. Playback Persistence runs the scoped EF queries against the existing context. Claim and mutation transactions stay in the current adapter for phase 20.

| Entry point | Result | Side effects |
| --- | --- | --- |
| Queue | Ordered waiting tracks and an optional current heading | The current-track reader can initialize playback state. Corrupt queued items can be marked skipped. |
| ViewQueue and GetQueue | Same waiting tracks without a current heading | Same conditional repair |
| History | Up to 25 canonical batches, newest first, ten per page | None |
| QueueFind | Up to ten matches by author or title, with original one-based indices | None |
| HTTP and realtime snapshots | Contiguous waiting indices and a separate display timeline | None |

The repair writer checks guild, occurrence and queued state in one update. A concurrent claim wins. Successful repair publishes the existing removal notification in the same transaction. Starting rows retain their positions and cannot be skipped by inspection. A cancellation must never be treated as a decode failure.

## Mobile and Identity

The existing authorized GET /guilds/{guildId}/queue and realtime provider call QueueSnapshotService. Both use the same versioned Playback.Contracts response records. Queue item IDs, enqueue group IDs, completion times, display order and the mobile Queued label for starting rows are preserved. No schema or mobile package changes are needed.

Captured labels and plain legacy names take precedence. Only unresolved mentions go to Identity, deduplicated across both lists in batches of 200. The local adapter reads only the needed profile columns. With Identity owner routing enabled, deploy Identity first. Its private POST /internal/v1/identity/requester-names accepts the authenticated gateway service without delegated claims. No profile lookup occurs inside a playback transaction. The public route still checks guild access before loading rows.

## Verification and rollback

Run MusicQueueServiceTests, PlaybackCommandRoutingTests, QueueSnapshotTests, QueueReadIntegrationTests, IdentityEndpointTests and the Identity database suite. Before rollout, check short and multipage history, a playing track with no waiting entries and HTTP versus realtime results in a test guild.

To roll back, revert the API and bot adapters, repository contracts and DI together before removing the additive Identity endpoint. Keep a single repair writer active. Already skipped occurrences remain skipped.
