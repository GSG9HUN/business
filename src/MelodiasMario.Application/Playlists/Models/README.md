# Models

Carries typed internal playlist workflow outcomes, source records and metadata.

## Overview

- `PlaylistCatalogStatus.cs`
- `PlaylistCatalogMutationResult.cs`
- `PlaylistTrackLoadResult.cs`
- `PlaylistTrackMetadata.cs`
- `PlaylistSnapshotTrack.cs`
- `QueuePlaylistCreationStatus.cs`
- `QueuePlaylistCreationResult.cs`

## Subfolders

### Persistence/

Contains the unchanged playlist metadata and ordered membership storage records.

**Files:** `PlaylistRecord.cs`, `PlaylistSummaryRecord.cs`, `PlaylistTrackRecord.cs`, `PlaylistTrackCreateRecord.cs`.

**Purpose:** Carry immutable repository projections without tracked persistence entities.

---

### Results/

Contains the existing playlist facade result DTOs and status enums.

**Files:** `LoadPlaylistResult.cs`, `ListPlaylistsResult.cs`, `ViewPlaylistResult.cs`, `PlaylistDto.cs`.

**Purpose:** Preserve existing Discord consumer results across the physical assembly move.

---

## Related Components

- `../Commands/` consumes these internal playlist contracts.
