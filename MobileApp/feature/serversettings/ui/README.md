# ui

The ui module of the independent server settings feature.

## Overview

The Route exhaustively separates ServerSettingsEffect.Navigation and ServerSettingsEffect.Message. Only Message reaches toastDataFor, which returns non-null MToastData. Effects are collected sequentially; navigation has no toast-mapper branch.

Uses commonMain for shared Android and iOS implementation and follows the player feature conventions. The music status freshness row uses the shared MMusicStatusDetail label/value model and is appended by musicStatusSheetState only when the full status is available.

## Subfolders

### src/

**Files:** `ServerSettingsRoute.kt`, `ServerSettingsScreen.kt` and `ServerSettingsEffectMessages.kt`.

**Purpose:** Binds presentation to shared M components, localized resources and colocated previews.

---

## Module Configuration

### `build.gradle.kts`

**Purpose:** Configures Android and iosArm64/iosSimulatorArm64 targets using the existing version catalog and feature dependency direction.

**Validation Checks:**

- The Android application build includes this module.
- iOS compilation requires macOS/Xcode.

## Related Components

- [serversettings](../README.md) - Complete behavior and ownership.
