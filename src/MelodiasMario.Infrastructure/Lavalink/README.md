# Lavalink

Implements provider-specific adapters for migrated playlist, search and Discovery workflows.

## Overview

- Application ports hide provider types from canonical workflows.
- Live playback sessions and lifecycle control remain in the bot for later migration phases.

## Subfolders

### Playlists/

**Files:** `PlaylistTrackLoader.cs`, `PlaylistSnapshotTrackDecoder.cs`.

**Purpose:** Load provider tracks and decode persisted queue sources without changing storage transactions.

---

### Search/

**Files:** `LavalinkSearchGateway.cs`, `LavalinkSearchClient.cs`, `MusicSearchResultMapper.cs`.

**Purpose:** Preserve capability caching, quotas, HTTP bounds, deployment options and provider result mapping.

---

### Discovery/

**Files:** `HttpDiscoveryProvider.cs`, `LavalinkLyricsProvider.cs`, `LavalinkRecommendationProvider.cs`.

**Purpose:** Preserve separate bot/mobile provider policies behind canonical Discovery ports.

## Related Components

- `../../MelodiasMario.Application/` - consumer-owned workflows and provider contracts.
