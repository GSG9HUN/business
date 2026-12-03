# Models

Contains users models consumed by the Application workflows.

## Overview

ProfileService keeps identity-only lookup separate from default settings creation. Theme validation precedes language normalization; null patch fields preserve existing values.

## Subfolders

### MobileApps/

Groups users mobileapps responsibilities.

**Files:**

- `MobileAppUserGuildRecord.cs`
- `MobileAppUserGuildUpsertRecord.cs`
- `MobileAppUserRecord.cs`
- `MobileAppUserUpsertRecord.cs`

**Purpose:** Keep workflow, ports and data contracts under their consuming feature.

---

### MobileAppUserSettings/

Groups users mobileappusersettings responsibilities.

**Files:**

- `MobileAppLanguageCode.cs`
- `MobileAppTheme.cs`
- `MobileAppUserSettingsPatchRecord.cs`
- `MobileAppUserSettingsRecord.cs`

**Purpose:** Keep workflow, ports and data contracts under their consuming feature.

---

## Components

### ProfileSettingsError

**Purpose:** Identifies settings validation failure without depending on HTTP error codes.

**Files:** `ProfileSettingsError.cs`

---

### ProfileSnapshot

**Purpose:** Carries persisted profile identity and settings before host presentation mapping.

**Files:** `ProfileSnapshot.cs`

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
