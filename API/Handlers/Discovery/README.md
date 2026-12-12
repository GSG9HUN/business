# Discovery

Authorizes discovery HTTP requests before personal storage or configured Lavalink access.

## Overview

Authorizes discovery HTTP requests before personal storage or configured Lavalink access.

## Components

### DiscoveryHandlers

**Purpose:** Reads recommendations and lyrics for the persisted current source, lists favorites in ten-entry pages, looks up current favorite status by owner/source index, saves idempotently and removes only caller-owned entries. Saving requires `expectedUri` to match the current persisted source. GET responses use `Cache-Control: no-store`. Recommendation responses include the seed TrackUri so the client can reject stale results and keep banner metadata aligned with the list.

**Methods:**

- `GET /api/guilds/{guildId}/discovery/recommendations`
- `GET /api/guilds/{guildId}/discovery/favorites?page=1`
- `GET /api/guilds/{guildId}/discovery/lyrics`
- `GET /api/guilds/{guildId}/discovery/current`
- `POST /api/guilds/{guildId}/discovery/favorites/current?expectedUri=...`
- `DELETE /api/guilds/{guildId}/discovery/favorites/{favoriteId}`

**Validation Checks:** Recommendations use Spotify radio or YouTube mix for supported sources; unsupported or missing seeds return empty content. Lyrics require the configured node's lyrics plugin. Provider failures remain retryable HTTP errors. Encoded sources and node credentials are never returned. All routes use the existing music-search rate limiter.

## Related Components

- [Endpoints](../../Endpoints/README.md) - Route registration.
- [MusicSearch](../MusicSearch/README.md) - Shared authorization and provider error patterns.
- `ICurrentTrackReader` captures the current source through a temporary read-only Playback adapter.
- `IDiscoveryClient` runs provider reads and personal favorites locally or through signed requests.
