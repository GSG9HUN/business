# ui

The ui module of the independent server settings feature.

## Overview

The Route exhaustively separates ServerSettingsEffect.Navigation and ServerSettingsEffect.Message. Only Message reaches toastDataFor, which returns non-null MToastData. Effects are collected sequentially; navigation has no toast-mapper branch.

Uses commonMain for shared Android and iOS implementation and follows the player feature conventions. The music status freshness row uses the shared MMusicStatusDetail label/value model and is appended by musicStatusSheetState only when the full status is available.

## Subfolders

### src/

**Files:**

- `navigation/ServerSettingsEntryProvider.kt`
- `ServerSettingsRoute.kt`
- `ServerSettingsScreen.kt`
- `ServerSettingsEffectMessages.kt`
- `components/ServerSettingsContent.kt`
- `components/ServerDjRolePicker.kt`

**Purpose:** Registers the Navigation3 entry and binds one `ServerSettingsUiState` to the screen. The content starts at the top on entry and keeps its position during playback updates. The DJ picker distinguishes a missing role from an unassigned role and emits a null role ID to clear the assignment.

---

## Module Configuration

### `build.gradle.kts`

**Purpose:** Configures Android and iosArm64/iosSimulatorArm64 targets using the existing version catalog and feature dependency direction.

**Validation Checks:**

- The Android application build includes this module.
- iOS compilation requires macOS/Xcode.

## Related Components

- [serversettings](../README.md) - Complete behavior and ownership.
