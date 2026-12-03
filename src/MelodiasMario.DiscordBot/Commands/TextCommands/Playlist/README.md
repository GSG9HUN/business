# Playlist

Exposes saved playlist creation, URL import, track editing, and queue loading through text commands.

## Overview

Playlist loading captures the requesting Discord username as separate queue metadata while retaining the original requester mention for bot responses.

- ViewPlaylistCommand delegates saved-list headings and rows to IResponseBuilder.BuildPlaylistPages; unused author/duration formatting has been removed. Empty/missing/error states use localized warnings/errors. Import replies use the count returned by the saved snapshot.

- Canonical text names and matching slash roots/dispatch targets use the shared CommandNames constants. Existing slash group and subcommand routes retain their own vocabulary.

- `ImportPlaylistCommand` imports external tracks into a new saved playlist. Usage demonstrates quoted multiword names and URL/search input; it does not save the active queue.

- Parses saved-playlist creation, import, editing, inspection and loading commands.
- Validates caller context and delegates playlist storage and playback to services.
- Provides localized descriptions, usage and operation outcomes. Empty read-only listings use informational responses; rejected changes use warnings and storage failures use errors.

## Classes

### AddSongToPlaylistCommand

**File:** `MelodiasMario/Commands/TextCommands/Playlist/AddSongToPlaylistCommand.cs`

**Purpose:** Handles the add song to playlist text command through validation, service, and localized response boundaries.

**Implements / inherits:** `ICommand`.

**Command identifier:** `addSong`. Message routing applies the configured prefix.

**Properties:**

```csharp
public string Name { get; }
public string Description { get; }
public string DescriptionKey { get; }
```

**Methods:**

- `ExecuteAsync` — Validates the message context, performs this command's action, and sends its localized outcome.

```csharp
public async Task ExecuteAsync(IDiscordMessage message);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await addSongToPlaylistCommand.ExecuteAsync(message);
```

---

### CreatePlaylistCommand

**File:** `MelodiasMario/Commands/TextCommands/Playlist/CreatePlaylistCommand.cs`

**Purpose:** Handles the create playlist text command through validation, service, and localized response boundaries.

**Implements / inherits:** `ICommand`.

**Command identifier:** `createPlaylist`. Message routing applies the configured prefix.

**Properties:**

```csharp
public string Name { get; }
public string Description { get; }
public string DescriptionKey { get; }
```

**Methods:**

- `ExecuteAsync` — Validates the message context, performs this command's action, and sends its localized outcome.

```csharp
public async Task ExecuteAsync(IDiscordMessage message);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await createPlaylistCommand.ExecuteAsync(message);
```

---

### DeletePlaylistCommand

**File:** `MelodiasMario/Commands/TextCommands/Playlist/DeletePlaylistCommand.cs`

**Purpose:** Handles the delete playlist text command through validation, service, and localized response boundaries.

**Implements / inherits:** `ICommand`.

**Command identifier:** `deletePlaylist`. Message routing applies the configured prefix.

**Properties:**

```csharp
public string Name { get; }
public string Description { get; }
public string DescriptionKey { get; }
```

**Methods:**

- `ExecuteAsync` — Validates the message context, performs this command's action, and sends its localized outcome.

```csharp
public async Task ExecuteAsync(IDiscordMessage message);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await deletePlaylistCommand.ExecuteAsync(message);
```

---

### ListPlaylistsCommand

**File:** `MelodiasMario/Commands/TextCommands/Playlist/ListPlaylistsCommand.cs`

**Purpose:** Handles the list playlists text command through validation, service, and localized response boundaries.

Lists saved playlists with track counts in numbered snapshot pages, at most ten items per page. Navigation edits the same embed and is restricted to the requesting user.

**Implements / inherits:** `ICommand`.

**Command identifier:** `listPlaylists`. Message routing applies the configured prefix.

**Properties:**

```csharp
public string Name { get; }
public string Description { get; }
public string DescriptionKey { get; }
```

**Methods:**

- `ExecuteAsync` — Validates the message context, performs this command's action, and sends its localized outcome.

```csharp
public async Task ExecuteAsync(IDiscordMessage message);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await listPlaylistsCommand.ExecuteAsync(message);
```

---

### LoadPlaylistCommand

**File:** `MelodiasMario/Commands/TextCommands/Playlist/LoadPlaylistCommand.cs`

**Purpose:** Handles the load playlist text command through validation, service, and localized response boundaries.

**Implements / inherits:** `ICommand`.

**Command identifier:** `loadPlaylist`. Message routing applies the configured prefix.

**Properties:**

```csharp
public string Name { get; }
public string Description { get; }
public string DescriptionKey { get; }
```

**Methods:**

- `ExecuteAsync` — Validates the message context, performs this command's action, and sends its localized outcome.

```csharp
public async Task ExecuteAsync(IDiscordMessage message);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await loadPlaylistCommand.ExecuteAsync(message);
```

---

### RemoveSongFromPlaylistCommand

**File:** `MelodiasMario/Commands/TextCommands/Playlist/RemoveSongFromPlaylistCommand.cs`

**Purpose:** Handles the remove song from playlist text command through validation, service, and localized response boundaries.

**Implements / inherits:** `ICommand`.

**Command identifier:** `removeSong`. Message routing applies the configured prefix.

**Properties:**

```csharp
public string Name { get; }
public string Description { get; }
public string DescriptionKey { get; }
```

**Methods:**

- `ExecuteAsync` — Validates the message context, performs this command's action, and sends its localized outcome.

```csharp
public async Task ExecuteAsync(IDiscordMessage message);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await removeSongFromPlaylistCommand.ExecuteAsync(message);
```

---

### RenamePlaylistCommand

**File:** `MelodiasMario/Commands/TextCommands/Playlist/RenamePlaylistCommand.cs`

**Purpose:** Handles the rename playlist text command through validation, service, and localized response boundaries.

**Implements / inherits:** `ICommand`.

**Command identifier:** `renamePlaylist`. Message routing applies the configured prefix.

**Properties:**

```csharp
public string Name { get; }
public string Description { get; }
public string DescriptionKey { get; }
```

**Methods:**

- `ExecuteAsync` — Validates the message context, performs this command's action, and sends its localized outcome.

```csharp
public async Task ExecuteAsync(IDiscordMessage message);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await renamePlaylistCommand.ExecuteAsync(message);
```

---

### ImportPlaylistCommand

**File:** `MelodiasMario/Commands/TextCommands/Playlist/ImportPlaylistCommand.cs`

**Purpose:** Imports external tracks into a new saved playlist through validation, service, and localized response boundaries.

**Implements / inherits:** `ICommand`.

**Command identifier:** `importPlaylist`. Message routing applies the configured prefix.

**Properties:**

```csharp
public string Name { get; }
public string Description { get; }
public string DescriptionKey { get; }
```

**Methods:**

- `ExecuteAsync` — Validates the message context, performs this command's action, and sends its localized outcome.

```csharp
public async Task ExecuteAsync(IDiscordMessage message);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await importPlaylistCommand.ExecuteAsync(message);
```

---

### ViewPlaylistCommand

**File:** `MelodiasMario/Commands/TextCommands/Playlist/ViewPlaylistCommand.cs`

**Purpose:** Handles the view playlist text command through validation, service, and localized response boundaries.

Displays every saved track through snapshot pages instead of truncating after ten tracks. ResponseBuilder renders persisted order/title and a localized playlist-name heading; author/duration values are not formatted for this view.

**Implements / inherits:** `ICommand`.

**Command identifier:** `viewPlaylist`. Message routing applies the configured prefix.

**Properties:**

```csharp
public string Name { get; }
public string Description { get; }
public string DescriptionKey { get; }
```

**Methods:**

- `ExecuteAsync` — Validates the message context, performs this command's action, and sends its localized outcome.

```csharp
public async Task ExecuteAsync(IDiscordMessage message);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await viewPlaylistCommand.ExecuteAsync(message);
```

---

## Related Components

- `MelodiasMario/Commands/TextCommands/README.md` — Parent feature overview and neighboring components.
- `MelodiasMario/README.md` — Project setup and architecture.
- `MelodiasMario/Constants/` — Centralizes identifiers used to select localized messages and validation errors.
- `MelodiasMario/Helper/` — Contains small adapters and utilities used by command and presentation boundaries.
- `MelodiasMario/Interface/` — Defines command and adapter boundaries used inside the bot executable.
- `MelodiasMario/Logging/` — Defines typed log messages and reusable scopes for bot operations.
- `MelodiasMario/Startup/DependencyInjection/` — Registers the runtime implementations used by these components.
