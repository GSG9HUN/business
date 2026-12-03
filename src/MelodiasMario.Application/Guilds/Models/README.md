# Models

Contains guilds models consumed by the Application workflows.

## Overview

GuildQueryService preserves membership ordering and loads bot status without granting access. GuildAccessService checks membership before premium; the API retains the PremiumRequired response and no-store header.

## Subfolders

### Guilds/

Groups guilds guilds responsibilities.

**Files:**

- `TwentyFourSevenSettingsRecord.cs`

**Purpose:** Keep workflow, ports and data contracts under their consuming feature.

---

## Components

### GuildSummary

**Purpose:** Pairs a persisted visible guild with its optional persisted bot presence.

**Files:** `GuildSummary.cs`

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
