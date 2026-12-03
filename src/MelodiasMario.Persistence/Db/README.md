# Db

Owns the EF Core context, design-time creation, and startup migration runner.

## Overview

- Defines the shared EF Core context, model configuration and design-time context factory.
- Coordinates startup schema migration with bounded handling of transient database readiness failures.

## Classes

### BotDbContext

**File:** `MelodiasMario.Persistence/Db/BotDbContext.cs`

**Purpose:** Owns the shared EF Core model and persisted guild, queue, playback, playlist, and mobile state.

Maps favorites, user picker/guild autoplay settings, guild vote/DJ settings and versioned custom presets independently of live players. Saved definitions survive leave; menus and autoplay history remain process-local.

**Implements / inherits:** `DbContext`.

**Properties:**

```csharp
// The set of persisted Discord guild records.
public DbSet<GuildDataEntity> GuildData { get; }
public DbSet<GuildPlaybackStateEntity> GuildPlaybackStates { get; }
public DbSet<GuildQueueItemEntity> GuildQueueItems { get; }
public DbSet<PlaybackBatchEntity> PlaybackBatches { get; }
public DbSet<PlaybackBatchItemEntity> PlaybackBatchItems { get; }
public DbSet<GuildRepeatListItemEntity> GuildRepeatListItems { get; }
public DbSet<GuildPremiumAuditEntity> GuildPremiumAudits { get; }
public DbSet<PlaylistEntity> Playlists { get; }
public DbSet<PlaylistTrackEntity> PlaylistTracks { get; }
public DbSet<BotControlCommandEntity> BotControlCommands { get; }
public DbSet<MobileAppUserEntity> MobileAppUsers { get; }
public DbSet<UserGuildEntity> UserGuilds { get; }
public DbSet<MobileRealtimeGuildMembershipEntity> MobileRealtimeGuildMemberships { get; }
public DbSet<MobileAppSessionEntity> MobileAppSessions { get; }
public DbSet<GuildBotStatusEntity> GuildBotStatus { get; }
public DbSet<MobileAppUserSettingsEntity> MobileAppUserSettings { get; }
```

---

### DatabaseMigrationRunner

**File:** `MelodiasMario.Persistence/Db/DatabaseMigrationRunner.cs`

**Purpose:** Applies pending EF migrations before application startup without taking ownership of the application's service provider.

Startup checks database readiness before querying migrations. Transient Npgsql connection failures retry up to eight times with exponential delay capped at 30 seconds. Permanent errors propagate, and caller cancellation interrupts waits.

**Methods:**

- `ApplyMigrationsIfNeededAsync` — Applies pending EF migrations in an asynchronous scope, forwarding application cancellation to database operations.

```csharp
public static async Task ApplyMigrationsIfNeededAsync(IServiceProvider services, CancellationToken cancellationToken = default);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await DatabaseMigrationRunner.ApplyMigrationsIfNeededAsync(services, cancellationToken);
```

---

## Factory Classes

### BotDbContextFactory

**File:** `MelodiasMario.Persistence/Db/BotDbContextFactory.cs`

**Purpose:** Creates PostgreSQL contexts for EF design-time tooling using environment-based connection settings.

**Implements / inherits:** `IDesignTimeDbContextFactory<BotDbContext>`.

**Methods:**

- `CreateDbContext` — Implements `CreateDbContext` using the contract shown below.

```csharp
public BotDbContext CreateDbContext(string[] args);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
var result = botDbContextFactory.CreateDbContext(args);
```

---

## Related Components

- `MelodiasMario.Persistence/README.md` — Parent feature overview and neighboring components.
- `MelodiasMario.Persistence/Configurations/BotControl/` — Defines EF Core table mappings for durable bot commands, their claim/completion state, and cross-process change signals.
- `MelodiasMario.Persistence/Configurations/GuildBotStatus/` — Defines EF Core table mappings for persisted bot voice presence, channel display metadata, and voice-user counts.
- `MelodiasMario.Persistence/Configurations/Guilds/` — Defines EF Core table mappings for guild defaults, premium state, and the mapped premium-audit schema.
- `MelodiasMario.Persistence/Configurations/MobileApps/` — Defines EF Core table mappings for mobile identities, guild access, refresh sessions, and realtime subscription membership.
- `MelodiasMario.Contracts/Interface/Service/Persistence/` — Shared interfaces and immutable values implemented by persistence.
