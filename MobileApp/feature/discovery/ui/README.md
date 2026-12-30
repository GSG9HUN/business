# ui

Contains discovery ui implemented in commonMain for Android and iOS.

## Overview

DiscoverySection is a shared core:model enum used by events, state, use cases, repositories and transport contracts. Only the internal core:network mapper translates it to an HTTP path segment. Header status uses shared prepared MusicStatusUiState, and effect collection is sequential.

The Route exhaustively separates DiscoveryEffect.Navigation and DiscoveryEffect.Message. Only Message reaches toastDataFor, which returns non-null MToastData. Effects are collected sequentially; navigation has no toast-mapper branch.

Text is rendered through MText. Discovery and the reorderable queue share MTrackRowContent through MTrackRow and MTrackItemRow. Refresh, favorite removal, autoplay presentation, loading and errors use their existing M components. DiscoveryEffectMessages exposes toastDataFor with success/error/warning helpers, and Screen previews live in DiscoveryScreen.kt.

The Autoplay row opens server settings from Recommendations and Favorites. Each newly selected section starts at the top. Appending a page keeps the existing list position.

The recommendations banner explains the captured playback source using its title and optional blurred artwork over theme colors. When provided, the response source URI must match the captured playback source. Older responses without source metadata use the captured source only while playback remains unchanged. Loading shows a placeholder; empty and failed results hide the card. Generation checks reject stale responses after navigation or source changes.

Recommendation results have a left-aligned section label, localized loaded-item count and icon refresh action. Track rows use plus icons for enqueueing and single-line ellipsis for long titles and artist names. Full titles remain available to accessibility services. The mini-player has no navigation button; back navigation belongs to the top bar.

DiscoveryIntro renders the HTML design's cyan overline, 24sp headline and muted 11sp description. DiscoveryScreen displays the guild/voice-room top-bar subtitle and mini-player pause and skip controls.

Contains discovery ui implemented in commonMain for Android and iOS.

## Subfolders

### src/

**Files:** `navigation/DiscoveryEntryProvider.kt`, `DiscoveryRoute.kt`, `DiscoveryScreen.kt`, `components/DiscoverySectionHeader.kt`, `components/SynchronizedLyrics.kt`, `MTrackRow (core:common-ui)`, `components/RecommendationBanner.kt`, `components/AutoplayNavigationRow.kt`, `DiscoveryEffectMessages.kt`, `strings.xml`.

**Purpose:** Binds Koin ViewModels to stateless Compose screens, shared top-bar and toast hosts, artwork and mini-player components. Resources support Hungarian and English.

## Components

### DiscoveryScreen

**Purpose:** Displays independently retryable loading, empty, error and content states. The Route handles lifecycle and navigation effects. The Screen reads `DiscoveryUiState` and reports all actions, including back, through `onEvent`.

---

### SynchronizedLyrics

**Purpose:** Highlights the current line and follows playback while the tab is visible. Dragging pauses automatic scrolling until the user returns to the current line or selects a seekable line. The selected line remains accessible when seeking is disabled. The screen retains the plain text, empty, loading and retry states.

## Related Components

- [discovery](../README.md) - Feature contracts and integration.
- `core:common-ui` - Shared components.
