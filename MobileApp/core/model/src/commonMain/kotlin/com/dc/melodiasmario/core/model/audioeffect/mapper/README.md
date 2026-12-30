# mapper

Pure recognition of the confirmed built-in sound profiles, shared by the editor and music info UI.

## Overview

MusicSoundProfile is shared by core:model, recognition, editor selection and status presentation. recognizeSoundProfile returns explicit built-in, Custom or Unknown identities. Editor tiles, the confirmed badge and music status use the same localized label mapper. `AudioEffectsCommandMapper` selects typed edits. Only `core:network` encodes API commands in `AudioEffectCommandApiMapper`. Named presets retain their own selection events.

Platform-independent contracts used by the music information panel without introducing UI dependencies.

## Components

### AudioEffectsProfileMapper

**Files:** AudioEffectsProfileMapper.kt

**Purpose:** Pure recognition of the confirmed built-in sound profiles, shared by the editor and music info UI.

## Related Components

- [Server settings](../../../../../../../../../../../../feature/serversettings/README.md) - Shared status presentation.
