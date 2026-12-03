# Status

Owns database health projection and guild status persistence ports.

## Overview

StatusQueryService returns connectivity diagnostics while propagating caller cancellation. Provider exceptions retain their existing message for host response mapping.

## Subfolders

### Models/

Groups status models responsibilities.

**Files:**

- `DatabaseStatus.cs`

**Purpose:** Keep workflow, ports and data contracts under their consuming feature.

---

### Ports/

Groups status ports responsibilities.

**Files:**

- Nested folders documented in `Ports/README.md`.

**Purpose:** Keep workflow, ports and data contracts under their consuming feature.

---

### Queries/

Groups status queries responsibilities.

**Files:**

- `StatusQueryService.cs`

**Purpose:** Keep workflow, ports and data contracts under their consuming feature.

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
