# Models

Carries inputs, statuses, and results for the playback use cases.

## Overview

- PlaybackControlResult.ResponseTitleKey optionally carries a localized outcome identity for compound commands. Severity remains governed by Success, HasWarning and IsInformational; pagination is unchanged.

- Describes playback outcomes, start reasons and acknowledgement states.
- Carries presentation and reconciliation data between playback services and command adapters.

## Models and Results

### PlaybackControlResult

**File:** `MelodiasMario/Interface/Service/Music/Playback/Models/PlaybackControlResult.cs`

**Purpose:** Carries the success state and response details of a playback control.

`TrackDisplayName` contains the author/title captured by a successful pause or resume. `Success`, `Message` and `ErrorCode` describe execution and presentation outcomes. `IsInformational` marks read-only success; `HasWarning` marks completed work with a caveat. `Information` and `Warning` factories retain successful execution semantics while selecting the appropriate Discord presentation. Optional `Pagination` carries a read-only page loader and starting content for Discord list presentation; the ordinary message remains available to other callers.

**Record declaration:**

```csharp
public sealed record PlaybackControlResult(bool Success, string Message, string? ErrorCode = null);
```

**Methods:**

- `Failed` — Creates a failed playback-control result with response details.

```csharp
public static PlaybackControlResult Failed(string message, string errorCode);
```

- `Succeeded` — Creates a successful playback-control result.

```csharp
public static PlaybackControlResult Succeeded(string message);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
var result = PlaybackControlResult.Failed(message, errorCode);
```

---

### PlaybackStartReason

**File:** `MelodiasMario/Interface/Service/Music/Playback/Models/PlaybackStartReason.cs`

**Purpose:** Identifies why a start was requested so next-track, repeat, and previous transitions can retain their distinct queue behavior.

**Values:**

```csharp
public enum PlaybackStartReason
{
    // Playback starts for the initial requested track.
    First,
    // Playback advances to the next queued track.
    QueueNext,
    // Playback starts from the queue after joining a voice channel.
    JoinQueue,
    // The current track is started again in single-track repeat mode.
    RepeatCurrent,
    // Playback starts a track from the repeated playback batch.
    RepeatList,
    // Playback starts a replacement or reloaded track.
    Reload,
    // Playback moves to the previous track in the active batch.
    Previous,
    // Playback restores the same durable queue item after confirmed disconnection.
    Recovery
}
```

---

### PlaybackStartResult

**File:** `MelodiasMario/Interface/Service/Music/Playback/Models/PlaybackStartResult.cs`

**Purpose:** Describes a start outcome without treating uncertain remote dispatch as confirmed failure.

**Record declaration:**

```csharp
public sealed record PlaybackStartResult(PlaybackStartStatus Status, Guid OperationId, long? QueueItemId = null);
```

---

### PlaybackStartStatus

**File:** `MelodiasMario/Interface/Service/Music/Playback/Models/PlaybackStartStatus.cs`

**Purpose:** Names the possible start outcomes, including an accepted start whose durable state still needs reconciliation.

`QueueFull` represents an atomic non-premium capacity rejection with no incoming tracks inserted. `Unknown` requires start reconciliation and must not be treated as a confirmed rollback.

**Values:**

```csharp
public enum PlaybackStartStatus
{
    // No item is available for the requested operation.
    Empty,
    // The track was queued without starting playback immediately.
    Queued,
    // The operation has started successfully.
    Started,
    // The attempt did not start playback.
    NotStarted,
    // Playback started, but the corresponding state update is still pending.
    StartedStatePending,
    // The operation's outcome could not be determined.
    Unknown,
    // A newer operation replaced this playback attempt.
    Superseded,
    // Another operation currently owns the required playback state.
    Busy,
    // Free guild queue capacity rejected the enqueue; no incoming tracks were added.
    QueueFull
}
```

---

## Related Components

- `MelodiasMario/Interface/Service/Music/Playback/README.md` — Parent feature overview and neighboring components.
- `MelodiasMario/README.md` — Project setup and architecture.
- `MelodiasMario/Startup/DependencyInjection/` — Registers the runtime implementations used by these components.
