# MobileApp

This is a Kotlin Multiplatform project targeting Android and iOS.

## Overview

Discovery follows the shared M-component, event/command-handler and Resource-flow conventions. Its ViewModel depends only on use cases; typed network DTOs handle serialization. Discovery and AudioEffects load through LoadDiscovery and LoadAudioEffects events from LaunchedEffect; onCleared owns final cleanup, with no Unload event. CurrentTrack favorite operations live in CurrentTrackFavoriteHandler and use runAction; Discovery reads also use runAction and its command handler follows the player command-operation structure. CurrentTrack, Discovery, AudioEffects, Queue, PlaylistTrack and Login share lifecycle-owned PresentationJobHandler instances. Previews are colocated with their components.

The [discovery feature](feature/discovery/README.md) adds Recommendations, Favorites and Lyrics as an internal destination. CurrentTrack hosts the confirmed-state heart and shortcut. Discovery uses authenticated API reads, existing personal favorites persistence, configured Lavalink providers, shared mini-player and terminal command acknowledgement. Hungarian and English resources match; Discovery includes a visual-only Autoplay footer under recommendations. Discovery lists show a section heading and item count, refresh/enqueue icon actions and single-line truncated track metadata; mini-player navigation is handled by the shared top bar. The recommendation banner binds the current source title/artwork to the returned recommendation URI and hides for empty or failed results. Feature test additions comprise thirteen Discovery scaffolds and five CurrentTrack favorite scaffolds; thirteen additional core scaffolds describe job-handler, DTO and resource-runner behavior. These placeholders provide no behavioral coverage.

Preset saving uses `SaveAudioEffectPresetUseCase` and `AudioEffectRepository.saveAudioEffectPreset`, which POST a typed `name`/`commands`/`overwrite` body to `/guilds/{guildId}/playback/audio-effects/presets`. `ApplyAudioEffectsUseCase` continues to use `/guilds/{guildId}/playback/audio-effects`; saving never invokes that use case. The unapplied draft remains editable after saving.

The audio-effect ViewModel observes shared playback through `PlaybackMonitorObserver` and uses `CommandLock` for foreground operations. Its `busy` flag implements `CommandUiState`, so command completion, failure and session disposal release the same lock without adding another busy flag.

Custom presets can save the edited draft without an earlier Apply and without changing live audio. Mobile sends the name, overwrite choice and draft setting edits to the dedicated preset endpoint; the API constructs the internal save operation, and the bot composes a definition from the authoritative snapshot under the existing save reservation, rechecks management/voice permissions, and persists it without committing filters to Lavalink. The dirty draft remains available for a later Apply. The custom-preset page uses a server callout and compact preset rows and ends with the create button and muted volume/24-7 exclusion note.

The EQ scrollbar shares the band row's measured scroll state and supports drag, track taps, accessible progress changes and right-to-left layouts. Hungarian/default and English resources contain matching keys and placeholder contracts; effect/profile names such as Nightcore and Equalizer intentionally remain identical.

Advanced sound includes a guild/voice-room top-bar subtitle separated by a Unicode middle dot, a cyan overline with 24sp headline and muted description, underline tabs, a cyan EQ reset at top right, the 15-band caption and visible horizontal-scroll indicator/hint. Filter rows open local-draft editing dialogs instead of switches. Only Apply advanced settings and Save as custom preset appear in the advanced footer. Keeping or cancelling a filter popup never sends a bot command; Apply commits the draft.

The audio-effect Screen has no Scaffold; the shared navigation layer owns page chrome and insets. Its Route uses the application toast host for effect feedback. Dialog-only form content stays in `AudioEffectsDialogs.kt`, related slider composables share `AudioSoundSlider.kt`, and substantial editor sections remain separate. Each visual component has previews beside its implementation, without a live ViewModel or network.

The sound editor includes live mini-player header, large icon profile tiles with a selected check mark, green confirmed-profile badge, right-aligned multiplier values, full-width icon actions, and the actual confirmed output-volume note. The basic page links to advanced sound; advanced back returns to basic settings, and basic back leaves without issuing a bot command. Mini-player play/pause uses explicit playback commands only. `AudioEffectsCurrentTrack` adapts feature state and callbacks to the shared `MCompactPlayer`; navigation stays in the feature-owned trailing action.

Audio-effect cyan accents (profile icons, multiplier values and the advanced-sound link icons) use the shared `MaterialTheme.colorScheme.secondary` defined for light and dark modes in `MelodiasMarioTheme.kt`. No feature-local cyan color is defined. Audio-effect labels use the shared `MText` component while preserving their inherited colors and typography.

Audio-effect sections use theme surfaces and section text directly. Preset dialogs reuse `MConfirmDialog` and `MTextInputDialog` from `core:common-ui`; the input dialog's optional `supportingContent` slot preserves the overwrite choice. Numeric display formatting belongs to the feature UI `formatter` package.

Audio-effect HTTP transport, remote data sources, repository contracts and implementations, use cases, DTOs and shared models use dedicated `audioeffect` packages in the existing core modules. Current-track repositories retain playback controls.

Now Playing opens the [audio effects editor](feature/audioeffect/README.md) through **Hangeffektek / Audio effects**, below the complete player card and above the upcoming queue. It includes four sound profiles, bass/speed/pitch, a 15-band EQ, eight advanced controls and guild-local custom presets. Edits remain local until Apply; controls read the persisted snapshot on entry and wait for durable terminal completion after changes. The additive `AddAudioEffectsSnapshot` migration is required by the updated API/bot. Output volume is independent. The editor owns separate `:feature:audioeffect:presentation` and `:feature:audioeffect:ui` modules, uses effect-driven Navigation3 navigation with guild-aware back-stack saving, and is registered through its own Koin module. The audio-effect Screen follows CurrentTrack with a Column, divider and loading/error/content selection; focused content, tab sections, actions and dialogs live in its `components` package. New audio-effects mobile tests are scaffolds only.

Requester labels in playback, queue, and history responses are plain names resolved by the API. Discord mention markup is not displayed as a name; old entries with no resolvable profile omit the requester label. The mobile DTO shape remains unchanged.

Now Playing includes `PlaybackVolumeControl`: a 0-200% server-volume slider with five-percent buttons. Dragging previews locally and releasing submits one durable command. Confirmed volume comes from playback snapshots; disconnected or pending controls are disabled, and values above 100% display an amplification notice. Unknown confirmed volume still allows absolute slider selection; relative five-percent buttons wait for a confirmed value. New mobile volume tests are scaffolds, not implemented coverage.

- Shared Kotlin presentation and domain logic in common source sets.
- Shared HTTP status validation rejects non-success responses; the API availability probe evaluates status codes explicitly.
- Android and iOS entry points with platform-specific adapters.
- Compose screens use shared queue, search, playback, and playlist components.
- Navigation and placeholder screens use the theme surface color as their page background, matching Profile in light and dark modes.
- Bottom navigation uses a distinct `surfaceContainerHigh` background and a subtle top divider while all navigation page backgrounds remain consistent.

## Subfolders

### androidApp/

Android entry point, foreground playback service, and native application integration.

**Files:**

- [`MainActivity.kt`](androidApp/src/main/kotlin/com/dc/melodiasmario/MainActivity.kt)
- [`build.gradle.kts`](androidApp/build.gradle.kts)

**Purpose:** Android entry point, foreground playback service, and native application integration.

---

### iosApp/

Native iOS application entry point, SwiftUI integration, and Xcode configuration.

**Files:**

- [`iOSApp.swift`](iosApp/iosApp/iOSApp.swift)
- [`ContentView.swift`](iosApp/iosApp/ContentView.swift)

**Purpose:** Native iOS application entry point, SwiftUI integration, and Xcode configuration.

---

### shared/

Application composition and navigation shared between Android and iOS.

**Files:**

- [`MelodiasMarioApp.kt`](shared/src/commonMain/kotlin/com/dc/melodiasmario/shared/ui/MelodiasMarioApp.kt)
- [`build.gradle.kts`](shared/build.gradle.kts)

**Purpose:** Application composition and navigation shared between Android and iOS.

---

### core/

Shared models, domain contracts, data access, presentation coordination, dependency injection, and Compose UI.

**Files:**

- [`README.md`](core/common-ui/README.md)
- [`README.md`](core/presentation/README.md)
- [`README.md`](core/network/README.md)

**Purpose:** Shared models, domain contracts, data access, presentation coordination, dependency injection, and Compose UI.

---

### feature/

Feature-specific presentation and UI modules wired into the shared application.

**Files:**

- [`audioeffect/README.md`](feature/audioeffect/README.md)
- [`QueueViewModel.kt`](feature/queue/presentation/src/commonMain/kotlin/com/dc/melodiasmario/feature/queue/presentation/QueueViewModel.kt)
- [`PlaylistTrackScreen.kt`](feature/playlisttrack/ui/src/commonMain/kotlin/com/dc/melodiasmario/feature/playlisttrack/ui/PlaylistTrackScreen.kt)

**Purpose:** Feature-specific presentation and UI modules wired into the shared application.

---

### gradle/

Version catalog and Gradle wrapper configuration used by the application modules.

**Files:**

- [`libs.versions.toml`](gradle/libs.versions.toml)
- [`gradle-wrapper.properties`](gradle/wrapper/gradle-wrapper.properties)

**Purpose:** Version catalog and Gradle wrapper configuration used by the application modules.

---

## Components

### PlaybackSeekBar

**Purpose:** CurrentTrack displays a seek slider backed by the existing Event, command handler, use case, repository, API and durable bot-command pipeline. A completed gesture submits one absolute position and the observed playback attempt ID to `POST /guilds/{guildId}/playback/seek`. The server rechecks that attempt under its existing playback reservation before remote seek and persistence, retaining pause state.

**Validation Checks:** Seeking is disabled while disconnected, while another command is in flight, for live/non-seekable tracks, or when older snapshots omit seek capability/attempt identity. A track/guild change discards the local drag preview. Terminal success, failure and an unconfirmed timeout have separate localized feedback. New seek tests are scaffolds only; real-device and live Discord/Lavalink acceptance remains required.

---

### AGENTS.md

**Purpose:** [AGENTS.md](AGENTS.md) defines the instructions agents must read before modifying this project. It covers Kotlin formatting and naming, module boundaries, Koin dependency injection, coroutine and state handling, Compose UI, KDoc, testing, and README maintenance. Non-Unit functions declare their return types explicitly; Unit-returning functions may omit the return annotation. Unit-returning function types and callbacks may also omit input parameter names, while retaining the `-> Unit` syntax required by Kotlin. Argument lists must have no trailing commas, calls must use named arguments wherever Kotlin supports them, and all existing and new non-Unit-returning function-type declarations throughout the project must name their input parameters descriptively, across every module and source set. New tests are created as test classes and named test-case scaffolds whose bodies contain only `throw NotImplementedError()`; test logic is implemented only when explicitly requested. Existing implemented tests are preserved. Variables, properties, and parameters must identify their specific type and role, such as `authRepository` rather than `repository`; only `uiState` and `effect`, including their backing properties, may retain these short generic names.

---

### MelodiasMarioTheme

**Purpose:** Compose screens and shared components read semantic colors directly from
`MaterialTheme.colorScheme`. Main text uses `onSurface`, supporting text uses
`onSurfaceVariant`, and content on filled primary controls uses `onPrimary`.
Surfaces use the `surface` / `surfaceContainer*` roles; borders use `outline`
or `outlineVariant`. Error and destructive states use `error` /
`errorContainer`; green success and online indicators use `tertiaryContainer`
with `onTertiaryContainer`.

`MelodiasMarioTheme` defines both palettes and follows the device theme when
System is selected. The former `MelodiasMarioThemeTokens` /
`MelodiasMarioColors` layer has been removed. `MText` keeps
`MaterialTheme.colorScheme.onSurfaceVariant` as its default color; callers
select a different semantic role explicitly when needed. Drawing callbacks
receive colors read in composable scope. Fixed artwork gradients and the
existing warning-toast accent remain explicit decorative colors.

See [core/common-ui/README.md](core/common-ui/README.md) for the shared UI color conventions.

Queue localization resources keep a single entry per key; duplicated button labels were consolidated to their updated short labels.

---

### core:presentation

**Purpose:** The core:presentation module contains shared command coordination, effects, action runners, queue reducers, search controllers, presentation models, and mappings. It depends on core:common and core:model, with no dependency on common-ui or domain. Compose components and localized labels remain in core:common-ui, which consumes the shared presentation contracts.

See [core/presentation/README.md](core/presentation/README.md) for module responsibilities and dependency direction.

---

### QueueViewModel

**Purpose:** The queue screen loads the selected guild through the shared playback monitor. It supports manual music input, provider and track/playlist search, pagination and retry, removing tracks, moving tracks, clearing and shuffling the queue, and returning to guild selection.

Queue mutations use command-id tracking and terminal realtime events. A matching terminal event or a terminal state returned in the HTTP response releases the command lock and refreshes the server snapshot. Pending commands have a 30-second timeout after acceptance. BotCommandCoordinator retains terminal events arriving before HTTP acceptance. Events missed during disconnection still require reconciliation. Remove uses one-based track numbers; move uses zero-based indexes. Moving a track updates the local list optimistically; an HTTP failure requests a fresh server snapshot.

Creating a playlist captures the displayed history, the current track, and the waiting queue in that order. Overlapping sections are deduplicated by queue occurrence ID; repeated source URLs remain separate occurrences. The controller, use case, repository, and remote data source submit one POST to `/guilds/{guildId}/playlists/from-queue`, carrying the playlist name, ordered URLs, and matching occurrence IDs. The use case validates the name, URL list, and occurrence IDs before submission. Backend validation and transaction handling enforce playlist limits and atomic persistence. Playback advancement after capture does not change the submitted snapshot. The UI reports success or failure and releases the command lock.

Queue and CurrentTrack share command locking, pending-command tracking, search, and queue-operation helpers through `core/presentation`. Feature-specific command handlers map their own events to these shared helpers; superseded feature-local helper implementations have been removed. Queue search cancels obsolete requests and resets results when the query, provider or result kind changes.

---

### Gradle and platform configuration

**Purpose:** Build the Android app to check compilation and packaging:

```powershell
.\gradlew.bat :androidApp:assembleDebug
```

If incremental compilation fails with the TrackSearchPrefix / DirtyData.dirtyLookupSymbols compiler error, retry without incremental compilation for that invocation:

```powershell
.\gradlew.bat :androidApp:assembleDebug '-Pkotlin.incremental=false'
```

Presentation tests include implemented behavior checks and explicit `NotImplementedError` scaffolds. New test cases remain scaffolds unless implementation is explicitly requested. Scaffolds and successful application builds do not establish behavior coverage.

* [/iosApp](./iosApp/iosApp) contains an iOS application. Even if youĂ˘â‚¬â„˘re sharing your UI with Compose Multiplatform,
  you need this entry point for your iOS app. This is also where you should add SwiftUI code for your project.

* [/shared](./shared/src) is for code that will be shared across your Compose Multiplatform applications.
  It contains several subfolders:
  - [commonMain](./shared/src/commonMain/kotlin) is for code thatĂ˘â‚¬â„˘s common for all targets.
  - Other folders are for Kotlin code that will be compiled for only the platform indicated in the folder name.
    Platform adapters live in the relevant source sets of their owning modules. For example, [core/common-ui/src/iosMain/kotlin](core/common-ui/src/iosMain/kotlin) contains native iOS UI adapters, and [core/common-ui/src/androidMain/kotlin](core/common-ui/src/androidMain/kotlin) contains Android UI adapters. This project does not configure a desktop JVM target.

**Usage:**

Use the run configurations provided by the run widget in your IDE's toolbar. You can also use these commands and options:

- Android app: `./gradlew :androidApp:assembleDebug`
- iOS app: open the [/iosApp](./iosApp) directory in Xcode and run it from there.

**Validation Checks:**

Use the run button in your IDE's editor gutter, or run tests using Gradle tasks:

- Android tests: `./gradlew :shared:testAndroidHostTest`
- iOS tests: `./gradlew :shared:iosSimulatorArm64Test`

Learn more about [Kotlin Multiplatform](https://www.jetbrains.com/help/kotlin-multiplatform-dev/get-started.html)Ă˘â‚¬Â¦

The commands above are run from the MobileApp root. The Android host test task runs shared-module host tests; the iOS simulator task runs shared-module tests on macOS with Xcode. Neither command covers every feature module.

---

### AppLockController

**Purpose:** An optional device-local application lock protects the foreground UI before session
restoration and after at least 30 seconds in the background. The profile switch uses
the existing event/effect path and is persisted separately from server profile settings.
Previewable controls receive immutable state rather than platform services.
This is a UI lock, not biometric key-bound token storage.

See [the shared lock controller](core/presentation/src/commonMain/kotlin/com/dc/melodiasmario/core/presentation/biometric/AppLockController.kt) for lock-state coordination and [the biometric UI adapters](core/common-ui/src/commonMain/kotlin/com/dc/melodiasmario/core/commonui/biometric) for platform integration and previews.

---

### PlaylistTrackViewModel and PlaylistTrackScreen

**Purpose:** The playlisttrack feature displays saved playlist details and supports search/manual track addition, confirmed removal, loading into the playback queue, refresh, and back navigation. Queue and playlist details both use the shared MTrackItemRow component for track display, removal, and reorder accessibility actions. Playlist removal retains its confirmation dialog. The row has a separate reorderEnabled flag so unsupported ordering stays disabled without disabling removal. The screen uses shared search, artwork, and reorder components. Shuffle and movement remain disabled until backend playlist-ordering endpoints are available.

PlaylistTrackViewModel follows the Queue event/handler and naming conventions, calls core runAction/runBotCommand resource runners directly without a playlist-specific Flow wrapper and shared manual-input validation, and retains the shared command coordinator and search controller. Unsupported ordering actions remain disabled.

PlaylistTrackRoute follows the QueueRoute convention: collect UI state, load data through events, and handle navigation/toast effects. PlaylistTrackEffectMessages owns localized toast mapping. PlaylistTrackScreen owns top-bar and floating-action-button configuration and forwards UI actions through onEvent.

---

### MobileRealtimeClient and PlaybackForegroundService

**Purpose:** Realtime subscriptions connect through MobileRealtimeClient.observeGuild. Playback notifications are started by the current-track screen and stopped by the service STOP action or task-removal callback. Artwork loading lives in PlaybackForegroundService. ReorderDragContainer owns its drop-target calculation. Queue commands use the existing realtime command tracking; no separate test-only polling use case is registered.

---

### BotCommandCoordinator

**Purpose:** QueueViewModel, CurrentTrackViewModel, and PlaylistTrackViewModel use the same core:presentation BotCommandCoordinator. It matches command, guild, and optional user IDs; retains early terminal events; and returns success, failure, or timeout while preserving cancellation. The shared `handleCompletion` method dispatches terminal outcomes; feature ViewModels supply refresh and feedback callbacks without duplicating trackPendingCommand methods. There is no playlist-specific coordinator or separate pending-command timer implementation.

---

### MPlaylistArtwork and PlaylistArtworkTheme

**Purpose:** Playlist cards, detail headers, and track rows consume the API `artworkUri`. Covers prefer the server-configured custom URL, then the first available track artwork. `MPlaylistArtwork` uses bundled Night Drive, Chill, or Workout covers when a matching name has no usable remote image. Other names use the existing gradient/music fallback. This also covers empty playlists.

The playlist card menu offers **Playlist cover**. Enter an absolute HTTP/HTTPS image URL, or save an empty field to restore automatic artwork. The authenticated request uses `PATCH /playlists/{playlistId}/artwork`; after saving, the playlist list reloads. English and Hungarian labels are included. This flow stores image URLs. Name matching selects local fallback themes; audio-genre inference, manual theme selection, image upload, and AI image generation are not implemented.

**Cover Name Matching:**

`PlaylistArtworkTheme.fromName` matches complete words, ignoring case and punctuation. Workout/Gym/Fitness/Training and EdzÄ‚Â©s choose Workout; Chill/Relax/Lofi and Nyugi choose Chill; Night/Drive/Synthwave and Ä‚â€°jszaka choose Night Drive. Ambiguous names use Workout, then Chill, then Night Drive priority. Matching is a display heuristic, not a claim about track genres. The images are bundled with the app and need no image-generation service.

---

### .editorconfig and Kotlin source contracts

**Purpose:** Kotlin sources use named arguments wherever supported, named function-type parameters, explicit imports, and descriptive dependency names. Public contracts use KDoc and explicit types. Shared UI models are kept in their own named files; preview helpers are private. Domain use cases propagate coroutine cancellation instead of converting it into a resource error. Existing implemented tests are preserved, while empty test cases explicitly throw `NotImplementedError()`.

The project `.editorconfig` enforces Kotlin indentation, final newlines, whitespace cleanup, and disabled trailing commas in IntelliJ-compatible editors.

Playlist cover updates and playlist-track deletion validate HTTP response status, so forbidden responses are surfaced as failures instead of successful mutations.

---

### QueueDto and playlist snapshot integration

**Purpose:** Staging BotCommandCoordinator and playback observer behavior is retained alongside displayTracks and batch history. Playlist list retrieval remains a GET without an artwork request body; custom artwork stays a separate PATCH. Atomic queue playlist saving retains captured URL/occurrence pairs.

## Related Components

- [core/common-ui](core/common-ui/README.md) - Shared Compose components and theme conventions.
- [core/presentation](core/presentation/README.md) - Shared command, playback, and search coordination.
- [iosApp](iosApp) - Native iOS entry point and platform setup.
- [core/network](core/network/README.md) - HTTP services, DTOs, and realtime transport contracts.
