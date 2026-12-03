# Queue

Maps track requests to durable queue items and batch-aware queue operations.

## Overview

Both ordinary enqueueing and play-next preserve `RequestedByDisplayName` when constructing durable queue inputs. Discord mention metadata remains unchanged.

- ClearQueueWithCountAsync exposes the affected row count returned by the same serializable database update; the existing ClearQueue contract remains available.

- Coordinates queue reads, enqueueing, removal, ordering and repeat-aware operations.
- Serializes tracks and delegates atomic state changes to queue repositories.
- Preserves occurrence identity and canonical batch membership.

## Classes

### MusicQueueService

**File:** `MelodiasMario/Service/Music/Queue/MusicQueueService.cs`

**Purpose:** Restores durable queue entries and applies queue edits and canonical batch-repeat operations.

`MoveToIndex` uses captured occurrence IDs and atomic repository ordering, preserving duplicates and canonical repeat order. `FindAsync` searches title/artist case-insensitively, returns at most ten matches with original one-based indices and leaves malformed records untouched. `EnqueueNextAsync` uses source-mode serialization and repository capacity checks. Active premium guilds can reorder queues above the non-premium cap; enqueue capacity is authoritative in the repository.

**Implements / inherits:** `IMusicQueueService`.

**Methods:**

- `GetQueue` — Restores waiting tracks and marks unparseable persisted queue entries skipped.

```csharp
public async Task<Queue<ILavaLinkTrack>> GetQueue(ulong guildId, CancellationToken cancellationToken = default);
```

- `GetRepeatableQueue` — Restores all canonical items of the active batch, including played tracks, logging unparseable entries.

```csharp
public async Task<IReadOnlyCollection<ILavaLinkTrack>> GetRepeatableQueue(
    ulong guildId,
    CancellationToken cancellationToken = default);
```

- `TryEnableBatchRepeatAsync` — Atomically enables repetition of the live canonical batch when it contains active playback work.

```csharp
public Task<bool> TryEnableBatchRepeatAsync(ulong guildId, CancellationToken cancellationToken = default);
```

- `ClearQueue` — Marks waiting tracks skipped while preserving the playing track and canonical batch history.

```csharp
public async Task ClearQueue(ulong guildId, CancellationToken cancellationToken = default);
```

- `EnqueueMany` — Serializes incoming tracks and appends their source metadata to the active batch and waiting queue.

```csharp
public async Task EnqueueMany(
    ulong guildId,
    IReadOnlyCollection<QueueTrackToEnqueue> tracks,
    CancellationToken cancellationToken = default);
```

- `HasTracks` — Reports whether the guild has durable waiting queue entries.

```csharp
public async Task<bool> HasTracks(ulong guildId, CancellationToken cancellationToken = default);
```

**Additional methods:** `ViewQueue`, `SetQueue`, `ShuffleQueue`, `RemoveAt`, `MoveToIndex`. See the source and its XML contracts for the complete parameter lists.

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
var result = await musicQueueService.GetQueue(guildId, cancellationToken);
```

---

## Related Components

- `MelodiasMario/Service/Music/README.md` — Parent feature overview and neighboring components.
- `MelodiasMario/README.md` — Project setup and architecture.
- `MelodiasMario/Service/Music/Tracks/` — Adapts Lavalink tracks to the persisted identity format used by queue and playlist storage.
- `MelodiasMario/Interface/Service/Music/Queue/` — Defines the queue boundary used by the bot music pipeline.
- `MelodiasMario/Interface/Service/Music/Tracks/` — Defines the tracks boundary used by the bot music pipeline.
- `MelodiasMario/Interface/Service/Music/Queue/Models/` — Carries inputs, statuses, and results for the queue use cases.
- `MelodiasMario/Startup/DependencyInjection/` — Registers the runtime implementations used by these components.
