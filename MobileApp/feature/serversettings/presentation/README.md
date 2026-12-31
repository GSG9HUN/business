# presentation

The presentation module of the independent server settings feature.

## Overview

Injected ViewModel use cases remain `private val` constructor properties, including dependencies passed to handlers or observers during initialization.

ServerSettingsEffect is a sealed hierarchy with Navigation and Message categories on one shared effect stream. Navigation retains destination arguments; messages carry feedback only. Collaborators that accept completion feedback use the Message subtype.

`PlaybackMonitorObserver` runs while the screen is visible. The ViewModel filters playback by guild and prepares connection and freshness flags for `ServerSettingsUiState`. Status sheet responses update only the sheet. The command handler submits typed `ServerSettingsChange` values through the domain use case.

## Subfolders

### src/

**Files:** `ServerSettingsViewModel.kt`, `ServerSettingsEvent.kt`, `ServerSettingsEffect.kt`, `ServerSettingsUiState.kt` and `ServerSettingsCommandHandler.kt`.

**Purpose:** Owns confirmed state, serialized events, commands and lifecycle cleanup without Compose dependencies.

---

## Module Configuration

### `build.gradle.kts`

**Purpose:** Configures Android and iosArm64/iosSimulatorArm64 targets using the existing version catalog and feature dependency direction.

**Validation Checks:**

- The Android application build includes this module.
- iOS compilation requires macOS/Xcode.

## Related Components

- [serversettings](../README.md) - Complete behavior and ownership.
