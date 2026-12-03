# Exceptions

Defines the implementation-independent error used for a uniqueness conflict.

## Overview

- `QueueCapacityExceededException` inherits `InvalidOperationException` and reports a rejected enqueue through `Limit`, `QueuedCount`, and `RequestedCount`; callers can distinguish expected capacity denial from uncertain database failures.

- Repositories translate a provider-specific uniqueness violation into UniqueConstraintConflictException so callers can produce a stable conflict outcome.
- Do not force callers to inspect Npgsql exception types or constraint codes to recognize an expected duplicate.

## Classes

### UniqueConstraintConflictException

**File:** `MelodiasMario.Contracts/Interface/Service/Persistence/Exceptions/UniqueConstraintConflictException.cs`

**Purpose:** Reports a translated unique-storage conflict while retaining the original persistence failure.

**Implements / inherits:** `Exception`.

---

## Related Components

- `MelodiasMario.Contracts/Interface/Service/Persistence/README.md` — Parent feature overview and neighboring components.
- `MelodiasMario.Contracts/README.md` — Project setup and architecture.
- `MelodiasMario.Persistence/` — Repository implementations and database mappings that consume these shared contracts.
