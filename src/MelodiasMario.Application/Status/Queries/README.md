# Queries

Contains status queries consumed by the Application workflows.

## Overview

StatusQueryService returns connectivity diagnostics while propagating caller cancellation. Provider exceptions retain their existing message for host response mapping.

## Components

### StatusQueryService

**Purpose:** Checks database health while preserving cancellation and diagnostic failures.

**Files:** `StatusQueryService.cs`

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
