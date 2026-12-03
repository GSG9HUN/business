# MelodiasMario.Application

Owns SDK-independent workflows and consumer-owned ports for the migrated backend features.

## Overview

- References Domain and Contracts, with Microsoft logging/options abstractions for existing contracts.
- Contains no EF, ASP.NET, Discord or Lavalink SDK dependency.
- Keeps cohesive CRUD services together; queue-to-playlist snapshot creation is an explicit use case.
- Playback sessions, reservations, workers and transport execution remain host-owned pending later phases.

## Subfolders

### Queue/

**Files:** `Ports/IQueueReader.cs`, `Queries/QueueQueryService.cs`, `Models/QueueReadSnapshot.cs`.

**Purpose:** Read waiting items and display history through the existing queue singleton, without changing writes or claims.

---

### Playlists/

**Files:** `PlaylistCatalogService.cs`, `PlaylistQueryService.cs`, `PlaylistMutationService.cs`, `PlaylistTrackMutationService.cs`, `Commands/CreatePlaylistFromQueueUseCase.cs`.

**Purpose:** Own playlist reads, metadata and source-track workflows, repository/provider ports and options. Host facades retain presentation and durable submission.

---

### Authentication/

**Files:** `AuthenticationService.cs`, `Ports/`, `Models/`.

**Purpose:** Coordinate OAuth state/ticket, session and refresh operations through protocol-free ports.

---

### Users/ and Guilds/

**Files:** `Users/ProfileService.cs`, `Guilds/Queries/GuildQueryService.cs`, `Guilds/Authorization/GuildAccessService.cs`.

**Purpose:** Coordinate profile settings, persisted membership, guild reads and premium access decisions.

---

### Status/ and BotRuntimeStatus/

**Files:** `Status/Queries/StatusQueryService.cs`, `BotRuntimeStatus/Ports/IBotRuntimeStatusRepository.cs`.

**Purpose:** Read existing runtime status and own the heartbeat storage contract. The heartbeat contract alone does not introduce a new worker or storage implementation.

---

### Search/ and Discovery/

**Files:** `Search/MusicSearchService.cs`, `Discovery/Favorites/FavoriteService.cs`, `Discovery/Lyrics/LyricsService.cs`, `Discovery/Recommendations/RecommendationService.cs`.

**Purpose:** Own query validation, favorite persistence coordination, lyrics fallback and bounded recommendation exclusions through provider ports. Autoplay execution state stays in the bot.

---

### Compatibility/

**Files:** `Validation/PlaylistNameValidator.cs`.

**Purpose:** Preserve source imports for the validator facade delegating to Domain. This is not binary type forwarding.

## Related Components

- `../MelodiasMario.Domain/` - pure playlist-name rule.
- `../MelodiasMario.Infrastructure/` - external protocol implementations.
- `../MelodiasMario.Persistence/` - existing transaction-preserving repository implementations.
- `../../docs/architecture/pr05-09-verification.md` - migration and validation limits.
