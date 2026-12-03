# MelodiasMario.Infrastructure

Implements external authentication, Discord OAuth and Lavalink adapters through Application-owned ports.

## Overview

- References Application only; no host or Persistence project reference.
- Owns SDK, JWT signing, HTTP transport, provider quotas and metadata mapping.
- Retains compatibility namespaces where imports previously came from the API or bot.
- Host composition selects provider implementations and retains existing runtime lifetimes.

## Subfolders

### Authentication/

**Files:** `AppTokenService.cs`, `AppAuthOptions.cs`, `OAuthStateStore.cs`, `AuthTicketStore.cs`.

**Purpose:** Sign existing JWTs and retain process-local single-use state/ticket behavior.

---

### Discord/OAuth/

**Files:** `DiscordOAuthService.cs`, `DiscordOAuthOptions.cs`, `Discord/Response/`.

**Purpose:** Exchange Discord OAuth tokens and map provider profiles/guild membership through the existing HTTP client.

---

### Lavalink/

**Files:** `Playlists/`, `Search/`, `Discovery/`.

**Purpose:** Implement playlist loading and snapshot decode, bounded HTTP search/capabilities and host-selected lyrics/recommendation providers. These adapters do not own playback sessions.

## Related Components

- `../MelodiasMario.Application/` - consumer-owned workflows and provider ports.
- `../MelodiasMario.Api/` - HTTP host composition.
- `../MelodiasMario.DiscordBot/` - Discord host composition and live playback ownership.
