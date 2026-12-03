# Utility

Exposes help, language selection, latency checks, and user tagging through slash commands.

## Overview

- Canonical text names and matching slash roots/dispatch targets use the shared CommandNames constants. Existing slash group and subcommand routes retain their own vocabulary.

- Language selection is server-scoped. Tagging mentions a server member in the existing wake-up response; native option binding is retained.

- Exposes help, language selection, latency checks and user tagging as slash commands.
- Forwards typed options to shared command handlers and localized responses.

## Subfolders

### Models/

Contains the SDK choice model consumed by `LanguageSlashCommand`.

**Files:**

- `Models/SlashLanguage.cs`

**Purpose:** Separate the language choice declaration from command execution. English and Hungarian retain the `en` and `hu` display names and existing namespace.

---

## Classes

### HelpSlashCommand

**File:** `MelodiasMario/Commands/SlashCommands/Utility/HelpSlashCommand.cs`

**Purpose:** Adapts the help slash command to shared command execution and interaction acknowledgement. Help defers before preparing its registry snapshot, then edits the accepted response with the same V2 category/detail flow as text help. The optional command argument opens details directly.

**Usage:** `/help` lists commands; `/help command:volume` displays a localized description and usage. The optional command name is forwarded through `ISlashCommandExecutor`.

**Methods:**

- `ExecuteAsync` — Routes the slash interaction through the shared command executor and acknowledgement policy.

```csharp
public Task ExecuteAsync(ISlashInteractionContext context, string? command = null);
```

- `Help` — Adapts the help slash route to its shared handler and interaction response policy.

```csharp
public Task Help(SlashCommandContext context, string? command = null);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await helpSlashCommand.ExecuteAsync(context);
```

---

### LanguageSlashCommand

**File:** `MelodiasMario/Commands/SlashCommands/Utility/LanguageSlashCommand.cs`

**Purpose:** Adapts the slash language-selection interaction to the shared language command and its localized response path.

**Related enum:**

```csharp
public enum SlashLanguage
{
    [ChoiceDisplayName("en")]
    Eng,
    [ChoiceDisplayName("hu")]
    Hu
}
```

**Methods:**

- `ExecuteAsync` — Routes the slash interaction through the shared command executor and acknowledgement policy.

```csharp
public Task ExecuteAsync(ISlashInteractionContext context, SlashLanguage language);
```

- `Language` — Adapts the language slash route to its shared handler and interaction response policy.

```csharp
public Task Language(SlashCommandContext context, [Parameter("language")][Description("Language to use")] SlashLanguage language);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await languageSlashCommand.ExecuteAsync(context, language);
```

---

### PingSlashCommand

**File:** `MelodiasMario/Commands/SlashCommands/Utility/PingSlashCommand.cs`

**Purpose:** Adapts the ping slash command to shared command execution and interaction acknowledgement.

**Methods:**

- `ExecuteAsync` — Routes the slash interaction through the shared command executor and acknowledgement policy.

```csharp
public Task ExecuteAsync(ISlashInteractionContext context);
```

- `Ping` — Adapts the ping slash route to its shared handler and interaction response policy.

```csharp
public Task Ping(SlashCommandContext context);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await pingSlashCommand.ExecuteAsync(context);
```

---

### TagSlashCommand

**File:** `MelodiasMario/Commands/SlashCommands/Utility/TagSlashCommand.cs`

**Purpose:** Adapts the tag slash command to shared command execution and interaction acknowledgement.

**Methods:**

- `Tag` — Adapts the tag slash route to its shared handler and interaction response policy.

```csharp
public Task Tag(SlashCommandContext context, [Parameter("user")][Description("Member you want to tag.")] DiscordMember member);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await tagSlashCommand.Tag(context, member);
```

---

## Related Components

- `MelodiasMario/Commands/SlashCommands/README.md` — Parent feature overview and neighboring components.
- `MelodiasMario/README.md` — Project setup and architecture.
- `MelodiasMario/Interface/Discord/` — Abstracts the Discord message, channel, guild, member, user, and voice-state values consumed by commands.
- `MelodiasMario/Interface/Service/SlashCommands/` — Connects DSharpPlus interactions to the shared text command pipeline.
- `MelodiasMario/Startup/DependencyInjection/` — Registers the runtime implementations used by these components.
