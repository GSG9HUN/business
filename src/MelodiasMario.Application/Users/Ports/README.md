# Ports

Contains users ports consumed by the Application workflows.

## Overview

ProfileService keeps identity-only lookup separate from default settings creation. Theme validation precedes language normalization; null patch fields preserve existing values.

## Subfolders

### MobileApps/

Groups users mobileapps responsibilities.

**Files:**

- `IMobileAppUserRepository.cs`
- `IMobileRealtimeMembershipRepository.cs`

**Purpose:** Keep workflow, ports and data contracts under their consuming feature.

---

### MobileAppUserSettings/

Groups users mobileappusersettings responsibilities.

**Files:**

- `IMobileAppUserSettingsRepository.cs`

**Purpose:** Keep workflow, ports and data contracts under their consuming feature.

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
