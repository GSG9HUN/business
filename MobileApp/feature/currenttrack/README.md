# currenttrack

Guild playback presentation and Compose controls for Now Playing, seeking, output volume and the upcoming queue.

## Overview

CurrentTrackFavoriteHandler owns favorite reads and mutations through runAction, with lifecycle-owned PresentationJobHandler jobs inside viewModelScope. Playback command jobs remain separately owned by the ViewModel. Job ownership checks reject stale source responses without a separate generation counter. The ViewModel coordinates favorite intentions without collecting Resource flows.

The player shortcuts use matching side-by-side outlined buttons with cyan icons. A confirmed favorite is displayed with the theme's red color.

The heart icon belongs to CurrentTrack. CurrentTrackEvent.FavoriteClicked is forwarded by CurrentTrackViewModel to CurrentTrackFavoriteHandler, which invokes shared favorite domain operations through runAction. The icon displays confirmed state, rejects overlapping clicks and refreshes uncertain outcomes before retry. The Screen has no composable favorite-content parameter, and the UI module does not depend on Discovery. DiscoveryClicked remains a navigation effect opening the separate discovery feature.

The Hangeffektek / Audio effects shortcut is outside the complete Now Playing card, below output volume and above the upcoming queue. The screen submits `CurrentTrackEvent.AudioEffectsClicked`; the ViewModel emits `CurrentTrackEffect.NavigateToAudioEffect` with the selected guild ID. The route forwards the effect to the shared Navigation3 back stack, which opens the independent [audioeffect feature](../audioeffect/README.md). CurrentTrack has no Gradle dependency on that feature and does not own the editor's ViewModel, resources or visibility state.

## Subfolders

### presentation/

Playback state, events, effects and command handling.

**Files:**

- `CurrentTrackViewModel.kt`
- `CurrentTrackEvent.kt`
- `CurrentTrackEffect.kt`
- `command/CurrentTrackCommandHandler.kt`
- `command/CurrentTrackFavoriteHandler.kt`
- `state/CurrentTrackUiState.kt`
- `state/CurrentTrackFavoriteUiState.kt`

**Purpose:** Coordinates shared domain operations, playback monitoring and one-time navigation intentions. `commonMain` contains platform-independent presentation. Existing seek and volume tests remain scaffolds. CurrentTrackFavoriteTest adds five favorite-operation scaffolds, each throwing NotImplementedError; these do not provide behavioral coverage.

---

### ui/

Composable playback rendering and navigation entry registration.

**Files:**

- `CurrentTrackRoute.kt`
- `CurrentTrackScreen.kt`
- `components/NowPlayingCard.kt`
- `components/CurrentTrackFavoriteButton.kt`
- `components/AudioEffectsNavigationButton.kt`
- `components/DiscoveryNavigationButton.kt`
- `presentation/navigation/CurrentTrackEntryProvider.kt`

**Purpose:** Renders playback state and translates navigation effects into callbacks supplied by the shared application layer. Hungarian and English shortcut labels remain owned by this module.

---

## Navigation

### CurrentTrackEffect.NavigateToAudioEffect

**Purpose:** Carries the guild selected when the navigation event was handled, without importing the target feature.

**Usage:**

```kotlin
onEvent(CurrentTrackEvent.AudioEffectsClicked)
```

**Validation Checks:**

- `./gradlew.bat :androidApp:assembleDebug` checks the shared module graph and Android packaging.
- Navigation test scaffolds record intended behavior and do not provide implemented coverage.

## Related Components

- [audioeffect](../audioeffect/README.md) - Independent sound editor and presentation.
- [core:presentation](../../core/presentation/README.md) - Shared command coordination.
- [MobileApp](../../README.md) - Application structure and build commands.
