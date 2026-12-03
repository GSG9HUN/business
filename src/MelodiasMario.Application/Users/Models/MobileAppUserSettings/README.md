# MobileAppUserSettings

Contains users mobileappusersettings consumed by the Application workflows.

## Overview

ProfileService keeps identity-only lookup separate from default settings creation. Theme validation precedes language normalization; null patch fields preserve existing values.

## Components

### MobileAppLanguageCode

**Purpose:** /// Defines supported mobile language codes and their case-insensitive input normalization.
///

**Files:** `MobileAppLanguageCode.cs`

---

### MobileAppTheme

**Purpose:** /// Defines accepted mobile theme values and normalization for optional theme patches.
///

**Files:** `MobileAppTheme.cs`

---

### MobileAppUserSettingsPatchRecord

**Purpose:** /// Carries immutable mobile app user settings patch values across the shared storage or mobile-command boundary.
///

**Files:** `MobileAppUserSettingsPatchRecord.cs`

---

### MobileAppUserSettingsRecord

**Purpose:** /// Carries immutable mobile app user settings values across the shared storage or mobile-command boundary.
///

**Files:** `MobileAppUserSettingsRecord.cs`

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
