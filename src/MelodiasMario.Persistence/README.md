# MelodiasMario.Persistence

This class library implements the solution's PostgreSQL storage using EF Core. The bot and API share its repositories, model configuration, migrations, and cross-process notification behavior through contracts defined in `MelodiasMario.Contracts`.

## Overview

Discovery repository ports and records are owned by `MelodiasMario.Application/Discovery/`; Persistence references Application and preserves its existing singleton registrations and transaction implementations. Playlist, identity, guild and status ports also belong to Application; the queue read port aliases the existing mutation repository singleton. Other storage contracts remain in Contracts during migration.

`AddAudioEffectsSnapshot` adds nullable JSONB `guild_playback_state.audio_effects_json`. `SetAudioEffectsAsync` stores only observed node filter maps (or explicit invalidation), publishes a transactional playback snapshot notification, and leaves output volume, pause/repeat flags and playback position untouched. The mobile editor explicitly synchronizes on entry rather than assuming persisted settings still belong to the active player.

`AddRequesterDisplayNames` adds nullable, bounded `requested_by_display_name` columns to queue occurrences and canonical batch items. Queue writers and replay paths preserve this value independently of Discord mention text. The bot startup migration runner applies pending schema changes when the updated image starts.

`AddPlaybackVolume` adds nullable `guild_playback_state.volume_percent`. `PlaybackStateRepository.SetVolumePercentAsync` persists confirmed output in a transaction with a `PlaybackSnapshotChanged` notification and retains playback progress. Generate/apply migrations through the existing EF design-time context; applying schema changes is a separate deployment step.

- Queue clearing can return the affected count from the committed serializable update. Existing no-count callers remain supported; the Discord response consumes this count without an earlier race-prone count query.

- Implements shared PostgreSQL storage for guilds, playback, queues, playlists and durable commands.
- Maps EF Core entities to SDK-independent repository contracts and result records.
- Coordinates transactional writes, concurrency retries and schema migrations.

## Subfolders

### Configurations/

Groups PostgreSQL table, key, index, relationship, and conversion mappings by feature.

**Files:**

- `README.md` — Overview and navigation to feature-specific source files.

**Purpose:** BotDbContext applies these IEntityTypeConfiguration implementations when constructing its EF model.

---

### Db/

Owns the EF Core context, design-time creation, and startup migration runner.

**Files:**

- `BotDbContext.cs`
- `BotDbContextFactory.cs`
- `DatabaseMigrationRunner.cs`

**Purpose:** Runtime repositories receive IDbContextFactory<BotDbContext>. BotDbContext applies feature configurations; DatabaseMigrationRunner applies pending migrations when called by bot startup.

---

### DependencyInjection/

Registers the shared PostgreSQL context factory, repositories, queue helpers, and command notifier.

**Files:**

- `PersistenceServiceCollectionExtensions.cs`

**Purpose:** Both executable projects call AddPersistenceServices with their connection string. Singleton repositories create short-lived contexts rather than sharing a tracked DbContext.

---

### Entities/

Groups tracked database entity types by storage feature.

**Files:**

- `README.md` — Overview and navigation to feature-specific source files.

**Purpose:** BotDbContext and feature repositories use these types; Configurations defines their PostgreSQL mapping.

---

### Migrations/

Contains chronological EF Core migration operations, generated metadata, and the current model snapshot.

**Files:**

- `BotDbContextModelSnapshot.cs`
- Timestamped migration and matching designer files.

**Purpose:** Records schema evolution applied by bot startup or explicit EF tooling.

---

### Properties/

Controls test access to internal persistence helpers.

**Files:**

- `AssemblyInfo.cs`

**Purpose:** AssemblyInfo.cs exposes selected internal code to the test assembly through a friend-assembly declaration.

---

### Repositories/

Implements shared storage contracts with EF Core and PostgreSQL-specific concurrency and notification behavior.

**Files:**

- `README.md` — Overview and navigation to feature-specific source files.

**Purpose:** Repositories open short-lived contexts, map entities to contract records, and publish change signals where required. Feature folders separate command, playback, queue, profile, and playlist storage.

---

## Related Components

- `MelodiasMario/` — Discord commands, live playback lifecycle, and the mobile command worker.
- `API/` — HTTP request handling, authentication, response mapping, and SignalR publication.
- `MelodiasMario.Contracts/` — Shared storage interfaces, immutable models, command payloads, and protocol names.
- `MelodiasMario.Persistence/` — PostgreSQL repository implementations, migrations, and database notifications.
- `MelodiasMario.Tests/` — Behavior tests and explicitly skipped planned cases.
- `AGENTS.md` — Implementation and detailed README conventions.
