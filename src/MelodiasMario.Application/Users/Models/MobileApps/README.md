# MobileApps

Contains users mobileapps consumed by the Application workflows.

## Overview

ProfileService keeps identity-only lookup separate from default settings creation. Theme validation precedes language normalization; null patch fields preserve existing values.

## Components

### MobileAppUserGuildRecord

**Purpose:** /// Carries immutable mobile app user guild values across the shared storage or mobile-command boundary.
///

**Files:** `MobileAppUserGuildRecord.cs`

---

### MobileAppUserGuildUpsertRecord

**Purpose:** /// Carries immutable mobile app user guild upsert values across the shared storage or mobile-command boundary.
///

**Files:** `MobileAppUserGuildUpsertRecord.cs`

---

### MobileAppUserRecord

**Purpose:** /// Carries immutable mobile app user values across the shared storage or mobile-command boundary.
///

**Files:** `MobileAppUserRecord.cs`

---

### MobileAppUserUpsertRecord

**Purpose:** /// Carries immutable mobile app user upsert values across the shared storage or mobile-command boundary.
///

**Files:** `MobileAppUserUpsertRecord.cs`

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
