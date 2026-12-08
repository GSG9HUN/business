# Playlists

Implements shared storage operations for saved playlist metadata and ordered, serialized playlist tracks.

## Overview

- `CreateSnapshotAsync` checks active guild premium inside its serializable transaction. Only free guilds are subject to `maxPlaylists` and `maxTracks`; premium does not bypass uniqueness, ownership, or storage validation.

- Callers resolve the contracts through AddPersistenceServices; implementations create contexts through IDbContextFactory and map database state into shared records.
- Forward caller cancellation through database I/O. Preserve transactional ownership and use the shared retry/rollback helpers where a multi-step mutation requires them.

## Classes

### PlaylistRepository

**File:** `DC bot.Persistence/Repositories/Playlists/PlaylistRepository.cs`

**Purpose:** Reads and mutates playlist state using short-lived contexts from the injected EF factory.

**Implements / inherits:** `IPlaylistRepository`.

**Methods:**

- `CreatePlaylistAsync` — Creates a guild-owned empty playlist and returns its durable identifier, reporting duplicate-name conflicts.

```csharp
public async Task<long> CreatePlaylistAsync(ulong guildId, string playlistName, CancellationToken cancellationToken = default);
```

- `GetByGuildAndNameAsync` — Reads the guild-owned playlist with the requested stored name.

```csharp
public async Task<PlaylistRecord?> GetByGuildAndNameAsync(
    ulong guildId,
    string playlistName,
    CancellationToken cancellationToken = default);
```

- `GetByGuildAsync` — Lists the guild's saved playlists with their persisted track counts.

```csharp
public async Task<IReadOnlyList<PlaylistSummaryRecord>> GetByGuildAsync(
    ulong guildId,
    CancellationToken cancellationToken = default);
```

- `GetByIdAsync` — Reads a queue item or playlist by its durable database identifier.

```csharp
public async Task<PlaylistRecord?> GetByIdAsync(long playlistId, CancellationToken cancellationToken = default);
```

- `DeleteAsync`, `RenameAsync` and `SetArtworkAsync` match the owning guild and durable ID in the write. Discord name lookups also require the original name to match. Deleting a playlist cascades to its own tracks.
- `ExistsAsync` checks name availability within the guild. The database unique constraint resolves competing writes.

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
var result = await playlistRepository.GetByGuildAndNameAsync(guildId, playlistName, cancellationToken);
```

---

### PlaylistTrackRepository

Reads ordered tracks for one playlist or a batch of authorized IDs.

### PlaylistTrackWriter

Implements the Playlists Core track repository. Preflight checks avoid unnecessary provider calls. Serializable writes repeat ownership and limit checks, preserve duplicate songs and store the command receipt atomically. Removal pins the row across retries and uses negative temporary positions before closing the gap.

## Related Components

- `DC bot.Persistence/Repositories/README.md` — Parent feature overview and neighboring components.
- `DC bot.Persistence/README.md` — Project setup and architecture.
- `DC bot.Persistence/Db/` — Owns the EF Core context, design-time creation, and startup migration runner.
- `DC bot.Persistence/Entities/Playlists/` — Represents the database rows used for saved playlist metadata and ordered, serialized playlist tracks.
- `DC bot.Persistence/Repositories/Guilds/` — Implements shared storage operations for guild defaults, premium state, and the mapped premium-audit schema.
- `DC bot.Persistence/Repositories/Shared/` — Provides PostgreSQL transaction retries and owned rollback handling shared by repositories.
- `DC bot.Contracts/Interface/Service/Persistence/` — Shared interfaces and immutable values implemented by persistence.
