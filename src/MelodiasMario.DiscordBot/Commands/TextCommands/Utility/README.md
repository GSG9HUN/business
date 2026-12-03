# Utility

Exposes help, language selection, latency checks, and user tagging through text commands.

## Overview

- Help layout changes remain inside HelpResponseBuilder: localized design headings/footers, icon controls, separate usage blocks and no alias section. HelpCommand validation and transport delegation remain unchanged.

- Canonical text names and matching slash roots/dispatch targets use the shared CommandNames constants. Existing slash group and subcommand routes retain their own vocabulary.

- Help usage includes actual slash syntax. Language selection changes the server preference; tag usage documents the existing mention, member-ID and username lookup.

- Handles command help, guild language selection, latency checks and user tagging.
- Resolves descriptions and usage using the guild language and configured command prefix.

## Classes

### HelpCommand

**File:** `MelodiasMario/Commands/TextCommands/Utility/HelpCommand.cs`

**Purpose:** Handles the help text command through validation, service, and localized response boundaries.

**Validation Checks:**

- Resolve command descriptions in the guild language through `DescriptionKey`.
- Accept `help [command]`; detailed lookup ignores case and resolves the registered command name.
- Present native Components V2 help with seven registry-backed categories, actual command counts and at most seven commands per category page.
- Open command details directly or from the current page selector. Details include existing bilingual text/slash usage, category, registered-alias guidance, prerequisites and a prefix-aware example. Back restores the category page; Categories returns home in the same message.
- Return localized guidance for unknown commands, extra arguments or guild-less entry. Delegate metadata, typed navigation and V2 layout to `IHelpResponseBuilder`; `DiscordPaginationService` owns sending, interactions, fallback and five-minute expiry.

**Usage:**

```text
!help
!help volume
!help music-config
```

Examples use `!`; runtime usage uses the configured prefix.

**Implements / inherits:** `ICommand`.

**Command identifier:** `help`. Message routing applies the configured prefix.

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
await helpCommand.ExecuteAsync(message);
```

---

### LanguageCommand

**File:** `MelodiasMario/Commands/TextCommands/Utility/LanguageCommand.cs`

**Purpose:** Handles the language text command through validation, service, and localized response boundaries.

**Implements / inherits:** `ICommand`.

**Command identifier:** `language`. Message routing applies the configured prefix.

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
await languageCommand.ExecuteAsync(message);
```

---

### PingCommand

**File:** `MelodiasMario/Commands/TextCommands/Utility/PingCommand.cs`

**Purpose:** Handles the ping text command through validation, service, and localized response boundaries.

**Implements / inherits:** `ICommand`.

**Command identifier:** `ping`. Message routing applies the configured prefix.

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
await pingCommand.ExecuteAsync(message);
```

---

### TagCommand

**File:** `MelodiasMario/Commands/TextCommands/Utility/TagCommand.cs`

**Purpose:** Handles the tag text command through validation, service, and localized response boundaries.

**Implements / inherits:** `ICommand`.

**Command identifier:** `tag`. Message routing applies the configured prefix.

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
await tagCommand.ExecuteAsync(message);
```

---

## Related Components

- `MelodiasMario/Commands/TextCommands/README.md` — Parent feature overview and neighboring components.
- `MelodiasMario/README.md` — Project setup and architecture.
- `MelodiasMario/Constants/` — Centralizes identifiers used to select localized messages and validation errors.
- `MelodiasMario/Interface/` — Defines command and adapter boundaries used inside the bot executable.
- `MelodiasMario/Logging/` — Defines typed log messages and reusable scopes for bot operations.
- `MelodiasMario/Exceptions/Localization/` — Represents failures while loading or resolving translation resources.
- `MelodiasMario/Startup/DependencyInjection/` — Registers the runtime implementations used by these components.
