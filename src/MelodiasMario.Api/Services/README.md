# Services

Contains HTTP-host composition and playback read-model helpers. Authentication and provider implementations have moved behind Application ports.

## Overview

- Authentication workflows live in Application; OAuth and token/cache adapters live in Infrastructure.
- Search query orchestration lives in Application; bounded provider HTTP, quotas and result mapping live in Infrastructure.
- The API retains HTTP mapping, rate-limit composition and requester display-name resolution.

## Subfolders

### MusicSearch/

**Files:** `MusicSearchRegistration.cs`.

**Purpose:** Bind existing options and compose typed HTTP clients, provider ports and endpoint rate limits.

---

### Playback/

**Files:** `RequesterDisplayNameResolver.cs`.

**Purpose:** Prefer captured requester names, resolve legacy mentions from stored mobile profiles and suppress unresolved markup without Discord network access.

## Related Components

- `../Hosting/DependencyInjection/` - host registration and JWT composition.
- `../../MelodiasMario.Application/Authentication/` - authentication workflows and ports.
- `../../MelodiasMario.Infrastructure/Authentication/` - signing and cache adapters.
- `../../MelodiasMario.Infrastructure/Discord/OAuth/` - Discord OAuth transport.
- `../../MelodiasMario.Application/Search/` - search orchestration and result contracts.
- `../../MelodiasMario.Infrastructure/Lavalink/Search/` - provider transport and mapping.
