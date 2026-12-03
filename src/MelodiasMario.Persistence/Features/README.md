# Features

Reserved target location for Features responsibilities within the Persistence layer.

## Overview

- This folder records placement ownership only; no implementation has been migrated here.
- Follow the project-level `AGENTS.md` before adding code.
- Add role-specific subfolders only when their first implementation is introduced.

## Subfolders

### Queue/

**Files:** `README.md`.

**Purpose:** Reserved target location for database adapters covering queue ordering, capacity and mutations.

---

### Playback/

**Files:** `README.md`.

**Purpose:** Reserved target location for database adapters covering playback positions, volume and attempt identity.

---

### Playlists/

**Files:** `README.md`.

**Purpose:** Reserved target location for database adapters covering playlist names and membership.

---

### AudioEffects/

**Files:** `README.md`.

**Purpose:** Reserved target location for database adapters covering audio effect state, presets and validation.

---

### Discovery/

**Files:** `README.md`.

**Purpose:** Reserved target location for database adapters covering favorites, recommendations and discovery preferences.

---

### Guilds/

**Files:** `README.md`.

**Purpose:** Reserved target location for database adapters covering guild access, premium and settings.

---

### Users/

**Files:** `README.md`.

**Purpose:** Reserved target location for database adapters covering user identity, profile and settings.

---

### BotCommands/

**Files:** `README.md`.

**Purpose:** Reserved target location for database adapters covering durable command submission, dispatch and completion.

---

### Status/

**Files:** `README.md`.

**Purpose:** Reserved v2 technical health-check owner, not a migrated implementation.

---

## Related Components

- `../AGENTS.md` - Persistence placement rules.
