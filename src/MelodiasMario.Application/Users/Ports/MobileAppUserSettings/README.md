# MobileAppUserSettings

Contains users mobileappusersettings consumed by the Application workflows.

## Overview

ProfileService keeps identity-only lookup separate from default settings creation. Theme validation precedes language normalization; null patch fields preserve existing values.

## Components

### IMobileAppUserSettingsRepository

**Purpose:** /// Defines shared storage operations for mobile app user settings repository, including caller cancellation and immutable result contracts.
///

**Files:** `IMobileAppUserSettingsRepository.cs`

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
