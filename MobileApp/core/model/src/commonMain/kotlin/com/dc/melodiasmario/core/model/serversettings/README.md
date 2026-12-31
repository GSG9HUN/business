# serversettings

Shared confirmed preferences, role identities and one-setting mutation input, with Discord identifiers preserved as strings.

## Overview

`ServerSettingsChange` permits one absolute change at a time. `Persistent`, `Autoplay` and `VoteSkip` each require a Boolean. `DjRole` takes a Discord role ID or null to clear the selection.

## Components

### Server settings contracts

**Purpose:** Shared confirmed preferences, role identities and one-setting mutation input, with Discord identifiers preserved as strings.

---

## Contracts

### Server settings model

**Files:** `ServerSettings.kt`, `ServerRole.kt`, `ServerSettingsChange.kt`

**Purpose:** Shared confirmed preferences, role identities and one-setting mutation input, with Discord identifiers preserved as strings.

## Related Components

- [Server settings feature](../../../../../../../../../../../feature/serversettings/README.md) - Presentation and rendering.
