# audioeffect

HTTP operations, transport DTOs and remote mapping for guild audio effects and presets.

## Overview

The explicit `saveAudioEffectPreset` operation persists the draft through POST `/guilds/{guildId}/playback/audio-effects/presets`. It does not use `applyAudioEffects` and never applies live settings. The save request carries the preset name, setting edits and overwrite consent; the existing command coordinator still waits for terminal completion.

This package is in `commonMain` and depends on `core:model` and `core:common`; it does not depend on domain or UI.

`AudioEffectApiService` sends GET/POST requests to `/guilds/{guildId}/playback/audio-effects`. `AudioEffectRemoteDataSourceImpl` maps DTOs to shared models. Command acceptance is separate from terminal bot completion. Koin discovers the service and data source through the existing network component scan.

## Subfolders

### mapper/

**Files:** `mapper/AudioEffectCommandApiMapper.kt`, `mapper/AudioEqualizerMapper.kt`

**Purpose:** Encodes typed commands for apply and save requests. On reads, the equalizer mapper expands sparse bands, validates explicit `gainDb` values and converts legacy `gain` values.

---

### dto/

Serializable request and response types.

**Files:**

- `dto/AudioEffectsDto.kt`
- `dto/AudioFiltersDto.kt`
- `dto/AudioTimescaleDto.kt`
- `dto/AudioKaraokeDto.kt`
- `dto/AudioRotationDto.kt`
- `dto/AudioChannelMixDto.kt`
- `dto/AudioLowPassDto.kt`
- `dto/AudioModulationDto.kt`
- `dto/AudioDistortionDto.kt`
- `dto/AudioEffectsRequestDto.kt`
- `dto/SaveAudioEffectPresetRequestDto.kt`

**Purpose:** Maps built-in filter fields to ordered parameters. Tremolo and vibrato share `AudioModulationDto`. Absent filters represent an unavailable snapshot, while an empty filter object represents neutral sound.

---

## Components

### AudioEffectApiService

**Purpose:** Sends authenticated audio-effect requests.

---

### AudioEffectRemoteDataSource

**Purpose:** Defines remote audio-effect access.

---

### AudioEffectRemoteDataSourceImpl

**Purpose:** Maps remote results to shared models.

---

## Related Components

- `core:network` - HTTP transport and remote data sources.
- `core:domain` - Repository contracts and use cases.
- `core:data` - Authorized repository implementations.
- `core:model` - Shared platform-independent values.
- `feature:audioeffect:presentation` - Draft editing and command completion.
