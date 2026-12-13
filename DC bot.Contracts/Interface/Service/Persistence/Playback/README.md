# Playback

Defines repository operations for current playback state, repeat flags, start ownership, and canonical batch metadata.

## Overview

IPlaybackStateRepository.SetSkipVotesAsync publishes counts for an expected current queue item; null pairs invalidate the projection. Counts must be nonnegative and thresholds positive. The caller serializes writes with the ready playback attempt.

`IPlaybackStateRepository.SetVolumePercentAsync` stores acknowledged 0-200% output and publishes a playback snapshot notification without changing track identity, pause state, or position timestamps.

- The bot and API consume these interfaces; concrete implementations and DI registration live in DC bot.Persistence unless noted below.
- Describe lookup absence, ordering, conditional mutation, and cancellation in the contract. Keep provider-specific SQL and EF types out of this boundary.

## Interfaces

### IPlaybackStateRepository

**File:** `DC bot.Contracts/Interface/Service/Persistence/Playback/IPlaybackStateRepository.cs`

**Purpose:** Defines shared storage operations for playback state repository, including caller cancellation and immutable result contracts.

**Methods:**

- `GetOrCreateAsync` — Reads the guild playback state or mobile-user settings, creating documented defaults when missing.

```csharp
Task<PlaybackStateRecord> GetOrCreateAsync(ulong guildId, CancellationToken cancellationToken = default);
```

- `SetCurrentTrackAsync` — Persists or clears current-track identity and its queue-item relationship, publishing the selected track event.

```csharp
Task SetCurrentTrackAsync(
    ulong guildId,
    string? trackIdentifier,
    long? queueItemId,
    CancellationToken cancellationToken = default);
```

- `SetCurrentTrackAsync` — Persists or clears current-track identity and its queue-item relationship, publishing the selected track event.

```csharp
Task SetCurrentTrackAsync(
    ulong guildId,
    string? trackIdentifier,
    long? queueItemId,
    string? realtimeEventName = null,
    CancellationToken cancellationToken = default);
```

- `SetPlaybackPositionAsync` — Persists playback position and pause state and publishes the selected playback event.

```csharp
Task SetPlaybackPositionAsync(ulong guildId, TimeSpan position, bool isPaused, CancellationToken cancellationToken = default);
```

- `SetPlaybackPositionAsync` — Persists playback position and pause state and publishes the selected playback event.

```csharp
Task SetPlaybackPositionAsync(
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

- `DC bot.Contracts/Interface/Service/Persistence/README.md` — Parent feature overview and neighboring components.
- `DC bot.Contracts/README.md` — Project setup and architecture.
- `DC bot.Contracts/Interface/Service/Persistence/Models/Playback/` — Defines shared records and state values for current playback state, repeat flags, start ownership, and canonical batch metadata.
- `DC bot.Persistence/` — Repository implementations and database mappings that consume these shared contracts.
