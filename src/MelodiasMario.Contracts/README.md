# MelodiasMario.Contracts

This class library defines the shared language used by the Discord bot, mobile API, and persistence implementation. It contains repository interfaces, immutable storage models, bot-command payloads and identifiers, and music-provider definitions. Playlist-name validation now belongs to `MelodiasMario.Domain/Playlists/`.

## Overview

- Discovery, playlist, identity, guild/status and bot runtime status storage ports and records now belong to `MelodiasMario.Application/`. Remaining storage ports are transitional; durable and realtime wire identifiers stay here.

- Queue clearing can return the affected count from the committed serializable update. Existing no-count callers remain supported; the Discord response consumes this count without an earlier race-prone count query.

- Defines SDK-independent data and operation contracts shared by the bot and API.
- Provides persistence interfaces, immutable records and durable command payloads.
- `BotControlCommandTypes.Queue` and `ImportPlaylist` retain legacy serialized identifiers for existing clients and queued commands; Discord command names are independent.

## Subfolders

### Configuration/

Playlist configuration now belongs to `MelodiasMario.Application/Playlists/Configuration/`; this directory retains migration navigation only.

**Files:**

- `README.md` - points to the canonical Application configuration.

**Purpose:** Direct consumers to Application-owned `PlaylistOptions`; defaults and DI binding remain unchanged.

---

### BotControl/

Defines command type identifiers, realtime event names, and optional execution-channel context shared by the API and bot.

**Files:**

- `BotControlCommandChannelContext.cs`
- `BotControlCommandTypes.cs`
- `MobileRealtimeEventNames.cs`

**Purpose:** The API writes commands using these names and Payloads; the worker reads them and the API publishes state updates using the shared event identifiers.

---

### Interface/

Groups contracts consumed across project boundaries.

**Files:**

- `README.md` — Overview and navigation to feature-specific source files.

**Purpose:** The Service/Persistence tree defines operations implemented by MelodiasMario.Persistence and used by the bot and API.

---

### Music/

Groups provider definitions used by both bot input resolution and API search.

**Files:**

- `README.md` — Overview and navigation to feature-specific source files.

**Purpose:** The Search subfolder defines provider IDs, prefixes, source-manager names, supported URLs, and capability metadata.

---

## Related Components

- `MelodiasMario/` — Discord commands, live playback lifecycle, and the mobile command worker.
- `API/` — HTTP request handling, authentication, response mapping, and SignalR publication.
- `MelodiasMario.Contracts/` — Shared storage interfaces, immutable models, command payloads, and protocol names.
- `MelodiasMario.Persistence/` — PostgreSQL repository implementations, migrations, and database notifications.
- `MelodiasMario.Tests/` — Behavior tests and explicitly skipped planned cases.
- `AGENTS.md` — Implementation and detailed README conventions.
