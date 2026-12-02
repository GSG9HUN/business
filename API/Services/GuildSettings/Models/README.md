# Models

Fresh Discord guild access and selectable role records.

## Overview

Role identifiers remain strings to preserve Discord snowflake precision.

## Components

### GuildSettingsAccess

**Files:** `GuildSettingsAccess.cs`

**Purpose:** Current guild name, computed management permission and role choices.

---

### GuildSettingsRole

**Files:** `GuildSettingsRole.cs`

**Purpose:** Current role identifier and name, excluding everyone.

## Related Components

- [GuildSettings](../README.md) - Authenticated Discord reads.
