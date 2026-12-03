# GuildBotStatus

Contains status guildbotstatus consumed by the Application workflows.

## Overview

StatusQueryService returns connectivity diagnostics while propagating caller cancellation. Provider exceptions retain their existing message for host response mapping.

## Components

### GuildBotStatusRecord

**Purpose:** /// Carries immutable guild bot status values across the shared storage or mobile-command boundary.
///

**Files:** `GuildBotStatusRecord.cs`

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
