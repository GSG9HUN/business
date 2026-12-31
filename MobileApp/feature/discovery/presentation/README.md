# presentation

Contains discovery presentation implemented in commonMain for Android and iOS.

## Overview

`DiscoveryUiState` includes guild playback and mini-player availability. `BackClicked` emits `DiscoveryEffect.Navigation.Back`. Opening Favorites requests the first page independently of playback updates.

DiscoverySection is a shared core:model enum used by events, state, use cases, repositories and transport contracts. Only the internal core:network mapper translates it to an HTTP path segment. Header status uses shared prepared MusicStatusUiState, and effect collection is sequential.

DiscoveryEffect is a sealed hierarchy with Navigation and Message categories on one shared effect stream. Navigation retains destination arguments; messages carry feedback only. Collaborators that accept completion feedback use the Message subtype.

Resource-based use cases, a dedicated DiscoveryCommandHandler, CommandLock and a lifecycle-owned PresentationJobHandler coordinate mutations. PlaybackMonitorObserver owns playback observation. Repository references are confined to the data/domain boundary.

The recommendations banner explains the captured playback source using its title and optional blurred artwork over theme colors. When provided, the response source URI must match the captured playback source. Older responses without source metadata use the captured source only while playback remains unchanged. Loading shows a placeholder; empty and failed results hide the card. Generation checks reject stale responses after navigation or source changes.

Contains discovery presentation implemented in commonMain for Android and iOS.

## Subfolders

### src/

**Files:** `DiscoveryViewModel.kt`, `command/DiscoveryCommandHandler.kt`, `DiscoveryUiState.kt`, `LyricsPlayback.kt`, `RecommendationBannerUiState.kt`, `DiscoveryEvent.kt`, `DiscoveryEffect.kt`, `DiscoveryModule.kt`, `DiscoveryViewModelTest.kt`, `LyricsPlaybackTest.kt`.

**Purpose:** Defines Compose-independent state and lifecycle-bound operations; `commonTest` contains intentionally unimplemented cases.

## Components

### DiscoveryViewModel

**Purpose:** Keeps personal reads separate from guild playback commands and preserves coroutine cancellation. Dependencies point to core domain/model/presentation; there is no UI dependency.

---

### LyricsPlayback

**Purpose:** Computes active line indices from the local receipt time of the playback position. A paused track keeps its reported position. While playing, the timeline waits for the next timestamp without polling the gateway. A new monitor position replaces the previous timeline. `DiscoveryCommandHandler` validates the guild, playback attempt, line and seek range before calling `SeekTrackUseCase`.

## Related Components

- [discovery](../README.md) - Feature contracts and integration.
- `core:domain` - Shared operations.
