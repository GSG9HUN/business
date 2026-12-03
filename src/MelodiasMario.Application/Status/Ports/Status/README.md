# Status

Contains status status consumed by the Application workflows.

## Overview

StatusQueryService returns connectivity diagnostics while propagating caller cancellation. Provider exceptions retain their existing message for host response mapping.

## Components

### IDbStatusCheck

**Purpose:** /// Defines shared storage operations for db status check, including caller cancellation and immutable result contracts.
///

**Files:** `IDbStatusCheck.cs`

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
