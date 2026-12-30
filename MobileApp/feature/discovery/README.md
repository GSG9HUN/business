# discovery

Provides guild-context recommendations, personal favorites and provider lyrics in an independent feature.

## Overview

`DiscoveryUiState` includes guild playback and mini-player availability. `BackClicked` emits `DiscoveryEffect.Navigation.Back`. A fresh shortcut selects the requested section even in the same guild. Returning from server settings retains the selected section. Favorites can load without a playback event.

DiscoverySection is a shared core:model enum used by events, state, use cases, repositories and transport contracts. Only the internal core:network mapper translates it to an HTTP path segment. Header status uses shared prepared MusicStatusUiState, and effect collection is sequential.

DiscoveryEffect separates navigation and feedback into nested Navigation and Message types while retaining one effect stream. The Route handles navigation and maps only Message to non-null toast data.

The Lyrics tab follows the playback monitor. Timed lines scroll with playback until the user drags the list. The return button resumes following. Tapping a line requests a seek to its start rounded down to whole seconds when the current track supports seeking. Providers with incomplete timing and older gateways retain plain text.

The header information button opens the shared HTML-style music status sheet; its refresh reads playback and discovery state without replaying a mutation.

The shared header gear opens the independent server settings feature for the current guild. The Autoplay footer also opens server settings for that guild.

DiscoveryViewModel starts from LoadDiscovery in the route's LaunchedEffect and cleans up in onCleared, following the player features: event collection, a dedicated DiscoveryCommandHandler, CommandLock, PlaybackMonitorObserver and PresentationJobHandler. Read requests use runAction with pure state reducers; playback commands use runBotCommand. DiscoveryCommandHandler dispatches to separate add, remove, skip and play/pause methods, following CurrentTrackCommandHandler. All injected data operations are use cases returning Flow<Resource<T>>. Discovery uses shared MText, MTrackRow metadata, MQueueRemoveButton, MRefreshButton, MSettingRow, MLoadingScreen and MErrorScreen. Preview functions live beside the rendered component.

The recommendations and favorites lists end with an Autoplay row: a leading sparkle icon, central title and description, and a trailing chevron. Selecting the row opens server settings.

The recommendations banner explains the captured playback source using its title and optional blurred artwork over theme colors. When provided, the response source URI must match the captured playback source. Older responses without source metadata use the captured source only while playback remains unchanged. Loading shows a placeholder; empty and failed results hide the card. Job ownership checks reject stale responses after navigation or source changes.

Recommendation results have a left-aligned section label, localized loaded-item count and icon refresh action. Track rows use plus icons for enqueueing and single-line ellipsis for long titles and artist names. Full titles remain available to accessibility services. The mini-player has no navigation button; back navigation belongs to the top bar.

The top bar shows the guild and voice-room names. The mini-player includes pause/resume, a server-acknowledged skip command with navigation kept in the shared top bar. Below it, the localized cyan overline, headline and muted description follow the HTML design.

Provides guild-context recommendations, personal favorites and provider lyrics in an independent feature.

## Subfolders

### presentation/

**Files:** `DiscoveryViewModel.kt`, `LyricsPlayback.kt`, `DiscoveryEvent.kt`, `DiscoveryEffect.kt`, `command/DiscoveryCommandHandler.kt`.

**Purpose:** Owns view loading, pagination, guild-change cancellation, onCleared cleanup and terminal command acknowledgement in `commonMain`. Depends on domain, model and presentation contracts.

---

### ui/

**Files:** `navigation/DiscoveryEntryProvider.kt`, `DiscoveryRoute.kt`, `DiscoveryScreen.kt`, `components/SynchronizedLyrics.kt`, `DiscoveryEffectMessages.kt`.

**Purpose:** Registers the Navigation3 entry and renders the three discovery tabs using Material 3 `SecondaryTabRow`, with matching Hungarian/default and English resources. Depends on this feature's presentation module and shared UI.

## Components

### DiscoveryViewModel

**Purpose:** Loads each selected view independently, pages personal favorites and waits for canonical queue/playback command completion. Provider views refresh when the shared current source changes. Failures remain retryable and terminal feedback is emitted through effects.

---

**Validation Checks:**

- The `commonTest` cases are scaffolds containing only `throw NotImplementedError()`; they provide no behavioral coverage.
- Android validation uses `.\\gradlew.bat :androidApp:assembleDebug`.
- iOS compilation and live provider validation require their respective environments.

## Related Components

- [currenttrack](../currenttrack/README.md) - Hosts the heart and discovery shortcut.
- [MobileApp](../../README.md) - Application module graph and build entry point.
- `core:domain`, `core:data`, `core:network` - Authenticated discovery operations.
