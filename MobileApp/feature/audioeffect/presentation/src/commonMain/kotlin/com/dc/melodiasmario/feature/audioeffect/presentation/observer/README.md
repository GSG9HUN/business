# observer

Lifecycle-bound periodic reads of stored audio settings.

## Overview

Polling uses the ViewModel's PresentationJobHandler, waits five seconds between reads and only reads when the editor can accept changes. The owner cancels it with all session jobs.

## Subfolders

This package has no subfolders.

## Components

### AudioEffectsSnapshotObserver

**Files:** `AudioEffectsSnapshotObserver.kt`

**Purpose:** Polling uses the ViewModel's PresentationJobHandler, waits five seconds between reads and only reads when the editor can accept changes. The owner cancels it with all session jobs.

## Related Components

- `AudioEffectsViewModel` - Owns session lifecycle, command locks and effect delivery.
- `core:presentation` - Shared resource runners and durable command coordination.
