# mapper

Pure recognition of the confirmed built-in sound profiles, shared by the editor and music info UI.

## Overview

MusicSoundProfile is shared by core:model, recognition, editor selection and status presentation. recognizeSoundProfile returns explicit built-in, Custom or Unknown identities. Editor tiles, the confirmed badge and music status use the same localized label mapper. Only AudioEffectsCommandMapper encodes built-in backend identifiers; user-named presets retain separate string-valued selection events.

Platform-independent contracts used by the music information panel without introducing UI dependencies.

## Components

### AudioEffectsProfileMapper

**Files:** AudioEffectsProfileMapper.kt

**Purpose:** Pure recognition of the confirmed built-in sound profiles, shared by the editor and music info UI.

## Related Components

- [Server settings](../../../../../../../../../../../../feature/serversettings/README.md) - Shared status presentation.
