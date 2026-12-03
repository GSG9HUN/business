# Ports

Contains status ports consumed by the Application workflows.

## Overview

StatusQueryService returns connectivity diagnostics while propagating caller cancellation. Provider exceptions retain their existing message for host response mapping.

## Subfolders

### GuildBotStatus/

Groups status guildbotstatus responsibilities.

**Files:**

- `IGuildBotStatusRepository.cs`

**Purpose:** Keep workflow, ports and data contracts under their consuming feature.

---

### Status/

Groups status status responsibilities.

**Files:**

- `IDbStatusCheck.cs`

**Purpose:** Keep workflow, ports and data contracts under their consuming feature.

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
