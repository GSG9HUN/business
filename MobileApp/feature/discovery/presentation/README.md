# presentation

Contains discovery presentation implemented in commonMain for Android and iOS.

## Overview

Resource-based use cases, a dedicated DiscoveryCommandHandler, CommandLock and a lifecycle-owned PresentationJobHandler coordinate mutations. PlaybackMonitorObserver owns playback observation. Repository references are confined to the data/domain boundary.

The recommendations banner explains the captured playback source using its title and optional blurred artwork over theme colors. When provided, the response source URI must match the captured playback source. Older responses without source metadata use the captured source only while playback remains unchanged. Loading shows a placeholder; empty and failed results hide the card. Generation checks reject stale responses after navigation or source changes.

Contains discovery presentation implemented in commonMain for Android and iOS.

## Subfolders

### src/

**Files:** `DiscoveryViewModel.kt`, `command/DiscoveryCommandHandler.kt`, `DiscoveryUiState.kt`, `RecommendationBannerUiState.kt`, `DiscoveryEvent.kt`, `DiscoveryEffect.kt`, `DiscoveryModule.kt`.

**Purpose:** Defines Compose-independent state and lifecycle-bound operations; commonTest contains thirteen intentionally unimplemented cases.

## Components

### DiscoveryViewModel

**Purpose:** Keeps personal reads separate from guild playback commands and preserves coroutine cancellation. Dependencies point to core domain/model/presentation; there is no UI dependency.

## Related Components

- [discovery](../README.md) - Feature contracts and integration.
- `core:domain` - Shared operations.
