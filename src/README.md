# src

Canonical backend implementations, separated into seven projects with inward dependency directions.

## Overview

The complete target feature ownership catalog is recorded in `../docs/architecture/feature-ownership.json` and explained in the architecture README. It covers the plan feature set and explicitly distinguishes prepared ownership from completed code migration.

All runtime C# implementations live here; the root-level projects were consolidated. Both hosts retain their existing assembly names and runtime responsibilities. PR05-09 extracts selected workflows while later playback/lifecycle migrations remain pending.

- All seven projects are included in `../MelodiasMario.sln`.
- Tests are separated under `../tests/`.
- Dockerfiles are in the two host directories; Compose keeps the existing topology.

## Subfolders

### MelodiasMario.Domain/

**Files:** `MelodiasMario.Domain.csproj`, `README.md`.

**Purpose:** Defines the MelodiasMario.Domain project boundary.

---

### MelodiasMario.Application/

**Files:** `MelodiasMario.Application.csproj`, `README.md`.

**Purpose:** Defines the MelodiasMario.Application project boundary.

---

### MelodiasMario.Contracts/

**Files:** `MelodiasMario.Contracts.csproj`, `README.md`.

**Purpose:** Defines the MelodiasMario.Contracts project boundary.

---

### MelodiasMario.Persistence/

**Files:** `MelodiasMario.Persistence.csproj`, `README.md`.

**Purpose:** Defines the MelodiasMario.Persistence project boundary.

---

### MelodiasMario.Infrastructure/

**Files:** `MelodiasMario.Infrastructure.csproj`, `README.md`.

**Purpose:** Defines the MelodiasMario.Infrastructure project boundary.

---

### MelodiasMario.DiscordBot/

**Files:** `MelodiasMario.DiscordBot.csproj`, `README.md`.

**Purpose:** Defines the MelodiasMario.DiscordBot project boundary.

---

### MelodiasMario.Api/

**Files:** `MelodiasMario.Api.csproj`, `README.md`.

**Purpose:** Defines the MelodiasMario.Api project boundary.

---

## Related Components

- `../docs/architecture/README.md` - migration and dependency policy.
