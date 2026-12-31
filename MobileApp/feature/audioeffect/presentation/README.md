# presentation

Guild-scoped audio-effect drafts, events, effects and ViewModel lifecycle.

## Overview

MusicSoundProfile is shared by core:model, recognition, editor selection and status presentation. recognizeSoundProfile returns explicit built-in, Custom or Unknown identities. Editor tiles, the confirmed badge and music status use the same localized label mapper. `AudioEffectsCommandMapper` selects typed edits. Only `core:network` encodes API commands in `AudioEffectCommandApiMapper`. Named presets retain their own selection events.

Injected ViewModel use cases remain `private val` constructor properties, including dependencies passed to handlers or observers during initialization.

AudioEffectsEffect is a sealed hierarchy with Navigation and Message categories on one shared effect stream. Navigation retains destination arguments; messages carry feedback only. Collaborators that accept completion feedback use the Message subtype.

Preset saving uses `SaveAudioEffectPresetUseCase` and `AudioEffectRepository.saveAudioEffectPreset`, which POST a typed `name`/`commands`/`overwrite` body to `/guilds/{guildId}/playback/audio-effects/presets`. `ApplyAudioEffectsUseCase` continues to use `/guilds/{guildId}/playback/audio-effects`; saving never invokes that use case. The unapplied draft remains editable after saving.

`PlaybackMonitorObserver` owns playback observation and stops when the editing session closes. CommandLock<AudioEffectsUiState> serializes submissions and play/pause through the stored isCommandInFlight property. Initial reads, manual refresh and preset paging run under the separate Read job and isLoading flag; read cleanup never releases the command lock. PresentationJobHandler ownership checks keep an old completion from releasing a newer session's lock. LoadAudioEffects and UI event dispatch start sessions and launch foreground jobs without blocking later events. onCleared handles final cleanup; changing guilds resets the previous session. Refresh and preset paging read settings directly; one snapshot request counter orders overlapping foreground and background reads.

AudioEffectsCommandHandler handles SavePreset through the dedicated save-only use case, awaits the owner's durable completion callback and refreshes metadata without discarding the draft. It also owns Apply, Reset, preset application/deletion and play/pause. AudioEffectsReadHandler uses runAction for user, snapshot and music-status reads; only the newest foreground/polling snapshot can commit. `AudioEffectsCommandMapper` builds ordered `AudioEffectCommand` values, and AudioEffectsSnapshotObserver polls through the same lifecycle-owned PresentationJobHandler.

AudioEffectsSnapshotMapper uses shared profile recognition when committing a confirmed snapshot and exposes the result as `AudioEffectsUiState.selectedProfile`. Background reads with a dirty draft retains both the previous confirmed settings and their profile; custom or unavailable settings use distinct Custom and Unknown profile identities. Display formatting and localized resource mapping remain in the UI module.

The module uses `commonMain` for shared Android/iOS functionality and depends on `core:domain`, `core:model`, `core:presentation` and `core:common`; the module is independent of CurrentTrack and Compose rendering. Android host compilation does not validate iOS; iOS framework builds require macOS/Xcode.

## Subfolders

### src/

Platform-independent implementation and configured source sets.

**Files:**

- `AudioEffectsViewModel.kt`
- `AudioEffectsEvent.kt`
- `AudioEffectsEffect.kt`
- `state/AudioEffectsUiState.kt`
- `model/AudioEffectControl.kt`
- `model/AudioEffectsTab.kt`
- `model/AudioEffectsJobKey.kt`
- `model/DraftUpdate.kt`
- `command/AudioEffectsCommandHandler.kt`
- `command/AudioEffectsReadHandler.kt`
- `mapper/AudioEffectsCommandMapper.kt`
- `mapper/AudioEffectsSnapshotMapper.kt`
- `observer/AudioEffectsSnapshotObserver.kt`
- `di/AudioEffectModule.kt`

**Purpose:** Owns the presentation responsibilities of the audio-effect feature. Test scaffolds remain unimplemented and must not be counted as passing behavioral tests.

---

## Module Configuration

### build.gradle.kts

**Purpose:** Configures the Android library and `iosArm64` / `iosSimulatorArm64` frameworks using the shared version catalog. The new module is included by the application through `shared`.

**Validation Checks:**

- `./gradlew.bat :androidApp:assembleDebug` verifies Android compilation and packaging of both modules.

## Related Components

- [audioeffect](../README.md) - Feature behavior, source ownership and navigation.
- [MobileApp](../../../README.md) - Application structure and build commands.
