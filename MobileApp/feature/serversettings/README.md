# serversettings

Independent guild music preferences for the CurrentTrack, AudioEffects and Discovery header gear actions.

## Overview

ServerSettingsEffect separates navigation and feedback into nested Navigation and Message types while retaining one effect stream. The Route handles navigation and maps only Message to non-null toast data.

The info panel uses the shared status rows and adds a playback freshness detail. Only settings reads replace the editable preferences. A delayed or failed status response cannot overwrite them.

The guild overline and body icons use the theme's cyan secondary role. Header and bottom-navigation icon colors are preserved. Inline waiting text is omitted; existing command locks and toast feedback remain. The header information button opens the same status panel as the status row.

- Loads confirmed 24/7 presence, autoplay, vote-skip and DJ-role settings with fresh Discord role choices and management rights.
- Uses LoadServerSettings events, a ViewModel coordinating use cases and realtime observers, ServerSettingsCommandHandler, runAction/runBotCommand, CommandLock and PresentationJobHandler.
- Applies one absolute preference per durable guild_settings command. The UI retains confirmed values until terminal acknowledgement and readback.
- Shows read-only controls without Manage Server permission and disables edits while reading or awaiting a command.
- Includes an anchored role dropdown with a clear option and a shared HTML-style music info bottom sheet backed by the playback monitor.
- Does not invent vote counts, preset names or countdown values that the shared snapshot does not expose.

## Subfolders

### presentation/

**Files:**

- `ServerSettingsViewModel.kt`
- `ServerSettingsEvent.kt`
- `ServerSettingsEffect.kt`
- state/ServerSettingsUiState.kt
- command/ServerSettingsCommandHandler.kt
- di/ServerSettingsModule.kt

**Purpose:** Coordinates guild reads, durable commands, local dialogs and onCleared cleanup in commonMain. Depends on `core:domain`, `core:model`, `core:presentation`, `core:realtime` and `core:common`.

---

### ui/

**Files:**

- `navigation/ServerSettingsEntryProvider.kt`
- `components/ServerSettingsContent.kt`
- `components/ServerDjRolePicker.kt`
- `ServerSettingsRoute.kt`
- `ServerSettingsScreen.kt`
- `ServerSettingsEffectMessages.kt`
- composeResources/values/strings.xml
- composeResources/values-en/strings.xml

**Purpose:** Registers `AppRoute.ServerSettings` and renders guild preferences with shared MText, MToggleRow, MSettingRow, an anchored Material dropdown, loading/error components and the shared top bar. Previews are colocated with ServerSettingsScreen. Depends on this feature's presentation module and shared UI/model contracts.

---

## Components

### ServerSettingsViewModel

**Purpose:** Serializes intentions, cancels obsolete guild reads, locks duplicate submissions and refreshes confirmed state after terminal outcomes. A timeout never automatically resubmits a mutation. Lifecycle cleanup uses onCleared; no open or Unload API is introduced.

**Validation Checks:**

- From MobileApp, .\gradlew.bat :androidApp:assembleDebug checks Android compilation and packaging.
- :feature:serversettings:presentation:compileAndroidHostTest compiles ten unimplemented ViewModel test scaffolds; these provide no behavioral coverage.
- Six domain use-case test scaffolds describe Resource and cancellation expectations.
- iOS requires macOS/Xcode. Live Discord/device validation requires the running API and bot.

## Related Components

- [CurrentTrack](../currenttrack/README.md) - Guild-context gear navigation.
- [AudioEffects](../audioeffect/README.md) - Guild-context gear navigation.
- [Discovery](../discovery/README.md) - Guild-context gear navigation.
- [MobileApp](../../README.md) - Module graph and build instructions.
- [API](../../../API/README.md) - Fresh Discord authorization and durable command acceptance.
