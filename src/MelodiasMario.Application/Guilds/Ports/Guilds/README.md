# Guilds

Contains guilds guilds consumed by the Application workflows.

## Overview

GuildQueryService preserves membership ordering and loads bot status without granting access. GuildAccessService checks membership before premium; the API retains the PremiumRequired response and no-store header.

## Components

### IGuildDataRepository

**Purpose:** /// Defines shared storage operations for guild data repository, including caller cancellation and immutable result contracts.
///

**Files:** `IGuildDataRepository.cs`

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
