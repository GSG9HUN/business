# audioeffect

Shared SDK-independent confirmed audio-effect settings and paged preset metadata.

## Overview

MusicSoundProfile is shared by core:model, recognition, editor selection and status presentation. recognizeSoundProfile returns explicit built-in, Custom or Unknown identities. Editor tiles, the confirmed badge and music status use the same localized label mapper. Only AudioEffectsCommandMapper encodes built-in backend identifiers; user-named presets retain separate string-valued selection events.

AudioEffectsSettings.equalizer contains fifteen integers in -12..12 dB. The curve package provides the matching whole-decibel bass curves used by the editor and confirmed-profile recognition; native gain values stay outside the shared model.

This package is in `commonMain` and has no dependency on network, repositories or UI.

`AudioEffectsSettings` stores speed, pitch, 15 whole-decibel equalizer gains and additional filter parameters. `AudioEffectsSnapshot` adds nullable confirmed settings, preset names, management permission and pagination. Null settings mean that the server has no confirmed filter snapshot.

## Subfolders

### mapper/

**Files:** AudioEffectsProfileMapper.kt

**Purpose:** Shares confirmed built-in sound recognition between the audio editor and music info panel; composite filters remain custom.

---

### curve/

**Files:** BassEqualizerCurves.kt

**Purpose:** Defines the predefined fifteen-band bass curves through `createBassEqualizerCurve(decibels)`, independently of profile recognition and transport conversion.

---

## Components

### MusicSoundProfile

**Files:** `MusicSoundProfile.kt`

**Purpose:** Shared semantic sound identity without display text or backend command spelling.

---

### AudioEffectsSettings

**Purpose:** Stores immutable effect parameters.

---

### AudioEffectsSnapshot

**Purpose:** Stores confirmed settings and paged preset metadata.

---

## Related Components

- `core:network` - HTTP transport and remote data sources.
- `core:domain` - Repository contracts and use cases.
- `core:data` - Authorized repository implementations.
- `core:model` - Shared platform-independent values.
- `feature:audioeffect:presentation` - Draft editing and command completion.
