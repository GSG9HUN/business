# Authorization

Contains guilds authorization consumed by the Application workflows.

## Overview

GuildQueryService preserves membership ordering and loads bot status without granting access. GuildAccessService checks membership before premium; the API retains the PremiumRequired response and no-store header.

## Components

### GuildAccessResult

**Purpose:** Describes the persisted membership and premium access decision.

**Files:** `GuildAccessResult.cs`

---

### GuildAccessService

**Purpose:** Owns the ordered persisted membership and active premium authorization policy.

**Files:** `GuildAccessService.cs`

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
