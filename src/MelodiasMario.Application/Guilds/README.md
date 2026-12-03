# Guilds

Owns visible guild projections and persisted membership/premium authorization.

## Overview

GuildQueryService preserves membership ordering and loads bot status without granting access. GuildAccessService checks membership before premium; the API retains the PremiumRequired response and no-store header.

## Subfolders

### Authorization/

Groups guilds authorization responsibilities.

**Files:**

- `GuildAccessResult.cs`
- `GuildAccessService.cs`

**Purpose:** Keep workflow, ports and data contracts under their consuming feature.

---

### Models/

Groups guilds models responsibilities.

**Files:**

- `GuildSummary.cs`

**Purpose:** Keep workflow, ports and data contracts under their consuming feature.

---

### Ports/

Groups guilds ports responsibilities.

**Files:**

- Nested folders documented in `Ports/README.md`.

**Purpose:** Keep workflow, ports and data contracts under their consuming feature.

---

### Queries/

Groups guilds queries responsibilities.

**Files:**

- `GuildQueryService.cs`

**Purpose:** Keep workflow, ports and data contracts under their consuming feature.

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
