# Playlists

Owns saved playlist queries, metadata changes, source imports and atomic queue snapshot creation. Existing CLR namespaces remain unchanged during this physical migration so hosts and persistence can rebuild together.

## Overview

- `PlaylistCatalogService` coordinates authorized identifier-based catalog reads, creation, rename, delete, artwork and membership changes.
- Name-based Discord operations use the existing cohesive query, mutation and track mutation services; the bot facade only delegates.
- Provider loading and encoded metadata decoding cross SDK-free ports; the API keeps authorization and HTTP mapping.
- Repository implementations retain SQL, serializable retries and complete snapshot transactions in Persistence.

## Subfolders

### Commands/

Contains metadata and track mutation services and the separate queue snapshot workflow.

**Files:** `PlaylistMutationService.cs`, `PlaylistTrackMutationService.cs`, `CreatePlaylistFromQueueUseCase.cs`.

**Purpose:** Preserve names, premium and configured limits, source ordering, cancellation and atomic persistence boundaries.

---

### Queries/

Contains the saved playlist query service and provider-independent display projection.

**Files:** `PlaylistQueryService.cs`, `PlaylistTrackDisplayMapper.cs`.

**Purpose:** Read saved names, counts and ordered source identities, skipping undecodable display entries as before.

---

### Ports/

Contains the playlist repository, provider and snapshot decoder interfaces and the existing playlist service facade contract.

**Files:** `IPlaylistRepository.cs`, `IPlaylistTrackRepository.cs`, `IPlaylistTrackProvider.cs`, `IPlaylistSnapshotTrackDecoder.cs`, `IPlaylistService.cs`.

**Purpose:** Keep SDK and persistence implementations outside Application.

---

### Models/

Contains internal operation outcomes, provider metadata, persisted read records and existing facade result models. These are internal consumer contracts rather than durable command payloads.

**Files:** `PlaylistCatalogMutationResult.cs`, `QueuePlaylistCreationResult.cs`, `PlaylistTrackLoadResult.cs`.

**Purpose:** Preserve explicit outcomes and transport-independent workflow values.

---

### Configuration/

Contains the existing playlist options and defaults.

**Files:** `PlaylistOptions.cs`.

**Purpose:** Supply existing guild, import and track limits without changing configuration keys.

---

## Related Components

- `../Queue/Ports/IQueueReader.cs` reads captured queue occurrences without mutation capabilities.
- `../../MelodiasMario.Infrastructure/Lavalink/Playlists/` resolves provider inputs and decodes persisted track identities.
- `../../MelodiasMario.DiscordBot/Service/Music/PlaylistService/` retains the delegating Discord facade.
- `../../MelodiasMario.Api/Handlers/Playlists/` retains access and HTTP/durable-command mapping.
