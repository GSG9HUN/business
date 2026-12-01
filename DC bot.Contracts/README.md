# DC bot.Contracts

This class library defines the shared language used by the Discord bot, mobile API, and persistence implementation. It contains repository interfaces, immutable storage models, bot-command payloads and identifiers, music-provider definitions, and shared playlist-name validation.

## Overview

EqualizerGainConverter keeps editor bounds, native gain bounds and curve parameters as private named constants. The normalization divisor is derived from the curve base; validation, the requested exponential formula, inverse conversion and rounding behavior are unchanged.

Music/Filters provides EqualizerGainConverter and AudioEffectsStorageCodec. They define whole-decibel EQ conversion and dB-tagged JSON storage shared by bot writes and API reads.

The playback repository contract includes an expiring nullable skip-vote count and listener threshold, with expected-queue-item writes and no persisted voter identities.

- Queue clearing can return the affected count from the committed serializable update. Existing no-count callers remain supported; the Discord response consumes this count without an earlier race-prone count query.

- Defines SDK-independent data and operation contracts shared by the bot and API.
- Provides persistence interfaces, immutable records, validation and durable command payloads.
- `BotControlCommandTypes.Queue` and `ImportPlaylist` retain legacy serialized identifiers for existing clients and queued commands; Discord command names are independent.

## Subfolders

### Configuration/

Defines shared configuration for persisted playlist capacity.

**Files:**

- `PlaylistOptions.cs`

**Purpose:** Defaults non-premium guilds to 5 saved playlists, 100 tracks per playlist and 100 tracks per import. Active premium bypasses count caps; naming, ownership, uniqueness and storage validation still apply.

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

**Purpose:** The Service/Persistence tree defines operations implemented by DC bot.Persistence and used by the bot and API.

---

### Music/

Groups provider definitions used by both bot input resolution and API search.

**Files:**

- `README.md` — Overview and navigation to feature-specific source files.

**Purpose:** The Search subfolder defines provider IDs, prefixes, source-manager names, supported URLs, and capability metadata.

---

### Validation/

Normalizes and validates playlist names consistently across bot and API entry points.

**Files:**

- `PlaylistNameValidator.cs`

**Purpose:** PlaylistNameValidator checks the name before a caller reaches a repository or submits a playlist command.

---

## Related Components

- `DC bot/` — Discord commands, live playback lifecycle, and the mobile command worker.
- `API/` — HTTP request handling, authentication, response mapping, and SignalR publication.
- `DC bot.Contracts/` — Shared storage interfaces, immutable models, command payloads, and protocol names.
- `DC bot.Persistence/` — PostgreSQL repository implementations, migrations, and database notifications.
- `DC bot tests/` — Behavior tests and explicitly skipped planned cases.
- `AGENTS.md` — Implementation and detailed README conventions.
