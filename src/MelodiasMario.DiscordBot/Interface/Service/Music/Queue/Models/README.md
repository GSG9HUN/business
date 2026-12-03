# Models

Carries inputs, statuses, and results for the queue use cases.

## Overview

`QueueTrackToEnqueue.RequestedByDisplayName` is an optional plain requester label. `RequestedBy` remains available for Discord mention rendering; queue services pass both values to shared persistence.

- Implementations live under Service/Music/Queue; commands and orchestrators exchange these contracts instead of constructing transport or persistence dependencies themselves.
- Result states distinguish completed, rejected, pending, and superseded work where applicable. Preserve ownership and cancellation semantics when adding an operation.

## Models and Results

### QueueTrackToEnqueue

**File:** `MelodiasMario/Interface/Service/Music/Queue/Models/QueueTrackToEnqueue.cs`

**Purpose:** Combines track, source, provider, and requester metadata for durable enqueueing.

**Record declaration:**

```csharp
public sealed record QueueTrackToEnqueue(
    ILavaLinkTrack Track,
    string? SourceQuery,
    TrackSearchMode? SourceSearchMode,
    string? RequestedBy);
```

---

## Related Components

- `MelodiasMario/Interface/Service/Music/Queue/README.md` — Parent feature overview and neighboring components.
- `MelodiasMario/README.md` — Project setup and architecture.
- `MelodiasMario/Interface/Service/Music/Tracks/` — Defines the tracks boundary used by the bot music pipeline.
- `MelodiasMario/Startup/DependencyInjection/` — Registers the runtime implementations used by these components.
