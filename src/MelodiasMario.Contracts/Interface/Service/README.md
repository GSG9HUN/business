# Service

Groups persistence abstractions used by application services and handlers.

## Overview

- Groups SDK-independent service and persistence contracts used across projects.
- Defines repository boundaries and immutable exchange models.

## Subfolders

### Persistence/

Defines the shared storage vocabulary for guild data, commands, queues, playback, playlists, and mobile identities.

**Files:**

- `README.md` — Folder overview and navigation to its source components.

**Purpose:** API handlers and bot services depend on these interfaces while persistence registrations select the implementations.

---

## Related Components

- `MelodiasMario.Contracts/Interface/README.md` — Parent feature overview and neighboring components.
- `MelodiasMario.Contracts/README.md` — Project setup and architecture.
- `MelodiasMario.Contracts/Interface/Service/Persistence/README.md` — Detailed component contracts and examples for this subfolder.
- `MelodiasMario.Persistence/` — Repository implementations and database mappings that consume these shared contracts.
