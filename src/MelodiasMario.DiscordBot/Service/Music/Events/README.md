# Events

Processes correlated track events and coordinates queue advancement.

## Overview

- Routes correlated playback events to queue progression and persistence.
- Coordinates repeat, manual queue priority and automatic continuation.

## Classes

### PlaybackEventHandlerService

**File:** `MelodiasMario/Service/Music/Events/PlaybackEventHandlerService.cs`

**Purpose:** Correlates SDK end events to current attempts and retires previous player subscriptions safely.

**Implements / inherits:** `IPlaybackEventHandlerService`.

**Methods:**

- `CleanupGuildAsync` — Disables and removes current and retired track-end subscriptions for the guild.

```csharp
public Task CleanupGuildAsync(ulong guildId);
```

- `RegisterPlaybackFinishedHandler` — Subscribes the current player to correlated end events while retiring previous subscriptions.

```csharp
public void RegisterPlaybackFinishedHandler(ulong guildId, ILavalinkPlayer connection, IDiscordChannel textChannel);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await playbackEventHandlerService.CleanupGuildAsync(guildId);
```

---

### TrackEndedHandlerService

**File:** `MelodiasMario/Service/Music/Events/TrackEndedHandlerService.cs`

**Purpose:** Completes the correlated attempt, then advances, reloads, repeats, or closes its batch.

Natural completion processes manual waiting tracks and repeat before bounded autoplay. Conditional empty-queue insertion and a second queue check preserve racing manual appends. Idle batch closure cannot clear playback state over newly queued work. Accepted events must match the current session/attempt; explicit correlated skip completion prevents a delayed SDK stop event from advancing twice.

**Implements / inherits:** `ITrackEndedHandlerService`.

**Methods:**

- `HandleTrackEndedAsync` — Completes the owned queue attempt, then reloads, repeats, advances, or closes the batch for its end reason.

```csharp
public async Task HandleTrackEndedAsync(
    PlaybackSession session,
    Guid operationId,
    long queueItemId,
    TrackEndedEventArgs args,
    IDiscordChannel textChannel);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await trackEndedHandlerService.HandleTrackEndedAsync(session, operationId, queueItemId, args, textChannel);
```

---

## Related Components

- `MelodiasMario/Service/Music/README.md` — Parent feature overview and neighboring components.
- `MelodiasMario/README.md` — Project setup and architecture.
- `MelodiasMario/Exceptions/Music/` — Distinguishes Lavalink failures, track-load failures, expired sessions, and busy control operations.
- `MelodiasMario/Interface/Discord/` — Abstracts the Discord message, channel, guild, member, user, and voice-state values consumed by commands.
- `MelodiasMario/Wrapper/Lavalink/` — Exposes Lavalink track metadata through ILavaLinkTrack.
- `MelodiasMario/Service/Music/Lifecycle/` — Coordinates per-guild player generations, control reservations, join validation, recovery, and ordered cleanup.
- `MelodiasMario/Startup/DependencyInjection/` — Registers the runtime implementations used by these components.
