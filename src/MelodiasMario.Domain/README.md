# MelodiasMario.Domain

Contains SDK-independent business rules shared through the application layer. This project has no project or package dependencies.

## Overview

- Owns playlist-name trimming and validation previously located in Contracts.
- Preserves the existing name length, newline rejection and output semantics.

## Subfolders

### Playlists/

Playlist business rules.

**Files:**

- `PlaylistNameValidator.cs`
- `README.md`

**Purpose:** Provide a single naming rule for both API and Discord consumers.

---

## Related Components

- `../MelodiasMario.Application/` - references these pure rules.
- `../docs/architecture/README.md` - layer policy and migration progress.
