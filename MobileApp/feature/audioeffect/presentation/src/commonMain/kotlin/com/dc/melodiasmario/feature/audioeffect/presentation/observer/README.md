# observer

Visible editor synchronization for stored audio settings.

## Overview

The observer conflates SignalR invalidations and reads the current page when loading and commands finish. Only disconnected editors poll every five seconds. The route stops background jobs when hidden and requests one read on return. Unapplied drafts survive these reads.

## Subfolders

This package has no subfolders.

## Components

### AudioEffectsSnapshotObserver

**Files:** `AudioEffectsSnapshotObserver.kt`

**Purpose:** The observer conflates SignalR invalidations and reads the current page when loading and commands finish. Only disconnected editors poll every five seconds. The route stops background jobs when hidden and requests one read on return. Unapplied drafts survive these reads.

## Related Components

- `AudioEffectsViewModel` - Owns session lifecycle, command locks and effect delivery.
- `core:presentation` - Shared resource runners and durable command coordination.
