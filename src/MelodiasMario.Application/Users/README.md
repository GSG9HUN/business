# Users

Owns persisted mobile profiles and partial user settings updates.

## Overview

ProfileService keeps identity-only lookup separate from default settings creation. Theme validation precedes language normalization; null patch fields preserve existing values.

## Subfolders

### Models/

Groups users models responsibilities.

**Files:**

- `ProfileSettingsError.cs`
- `ProfileSnapshot.cs`

**Purpose:** Keep workflow, ports and data contracts under their consuming feature.

---

### Ports/

Groups users ports responsibilities.

**Files:**

- Nested folders documented in `Ports/README.md`.

**Purpose:** Keep workflow, ports and data contracts under their consuming feature.

---

## Components

### ProfileService

**Purpose:** Owns profile lookup, default settings creation and validated partial settings updates.

**Files:** `ProfileService.cs`

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
