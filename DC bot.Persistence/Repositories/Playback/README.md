# Playback

Implements shared storage operations for current playback state, repeat flags, start ownership, and canonical batch metadata.

## Overview

New AudioEffectsJson snapshots supplied by PlaybackFilterService carry an explicit equalizerUnit=dB marker and integer gainDb values. Storage remains JSONB; API reads normalize legacy untagged native-gain snapshots without requiring a schema migration.

SetSkipVotesAsync updates only the expected current queue item, retains playback position/volume and publishes changed counts transactionally. A heartbeat refreshes the projection timestamp without redundant notifications. SetCurrentTrackAsync clears the projection even for repeated occurrences of the same source.

`PlaybackStateRepository.SetAudioEffectsAsync` persists the last authoritative filter map in nullable JSONB, updates the general timestamp and publishes `PlaybackSnapshotChanged` transactionally. It retains volume, progress and playback identity. `GetOrCreateAsync` returns unknown filters as null; it does not invent a neutral active player.

`PlaybackStateRepository.SetVolumePercentAsync` validates 0-200, changes only volume and the general update timestamp, and publishes `PlaybackSnapshotChanged` in the same transaction. It does not modify `PositionUpdatedAtUtc`, pause/repeat state, or other guilds.


- Callers resolve the contracts through AddPersistenceServices; implementations create contexts through IDbContextFactory and map database state into shared records.
- Forward caller cancellation through database I/O. Preserve transactional ownership and use the shared retry/rollback helpers where a multi-step mutation requires them.
- Playback start confirmation checks operation ownership before committing the selected queue item. Notification helpers publish invalidation signals; consumers reload snapshots instead of interpreting the signal as complete playback state.

## Classes

### PlaybackRealtimeNotifier

**File:** `DC bot.Persistence/Repositories/Playback/PlaybackRealtimeNotifier.cs`

**Purpose:** Publishes playback realtime notifications within the caller's database transaction.

**Methods:**

- `NotifyPlaybackUpdatedAsync` — Publishes a playback event through the current database transaction; non-relational test providers are skipped.

```csharp
public static Task NotifyPlaybackUpdatedAsync(
    BotDbContext dbContext,
    ulong guildId,
    string eventName,
    CancellationToken cancellationToken);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await PlaybackRealtimeNotifier.NotifyPlaybackUpdatedAsync(dbContext, guildId, eventName, cancellationToken);
```

---

### PlaybackStateRepository

**File:** `DC bot.Persistence/Repositories/Playback/PlaybackStateRepository.cs`

**Purpose:** Reads and mutates playback state state using short-lived contexts from the injected EF factory.

**Implements / inherits:** `IPlaybackStateRepository`.

**Methods:**

- `GetOrCreateAsync` — Reads the guild playback state or mobile-user settings, creating documented defaults when missing.

```csharp
public async Task<PlaybackStateRecord> GetOrCreateAsync(ulong guildId, CancellationToken cancellationToken = default);
```

- `SetCurrentTrackAsync` — Persists or clears current-track identity and its queue-item relationship, publishing the selected track event.

```csharp
public async Task SetCurrentTrackAsync(
    ulong guildId,
    string? trackIdentifier,
    long? queueItemId,
    string? realtimeEventName = null,
    CancellationToken cancellationToken = default);
```

- `SetPlaybackPositionAsync` — Persists playback position and pause state and publishes the selected playback event.

```csharp
public async Task SetPlaybackPositionAsync(
    ulong guildId,
    TimeSpan position,
    bool isPaused,
    string? realtimeEventName = null,
    CancellationToken cancellationToken = default);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
var result = await playbackStateRepository.GetOrCreateAsync(guildId, cancellationToken);
```

---

### Repeat mode

Playback.Core owns IRepeatModeRepository. Playback.Persistence updates the flags, compatibility snapshot and realtime event in one transaction. See docs/architecture/PlaybackContinuationMigration.md.

## Related Components

- `DC bot.Persistence/Repositories/README.md` — Parent feature overview and neighboring components.
- `DC bot.Persistence/README.md` — Project setup and architecture.
- `DC bot.Persistence/Db/` — Owns the EF Core context, design-time creation, and startup migration runner.
- `DC bot.Persistence/Entities/Playback/` — Represents the database rows used for current playback state, repeat flags, start ownership, and canonical batch metadata.
- `DC bot.Persistence/Repositories/Guilds/` — Implements shared storage operations for guild defaults, premium state, and the mapped premium-audit schema.
- `DC bot.Persistence/Repositories/Shared/` — Provides PostgreSQL transaction retries and owned rollback handling shared by repositories.
- `DC bot.Contracts/Interface/Service/Persistence/` — Shared interfaces and immutable values implemented by persistence.
