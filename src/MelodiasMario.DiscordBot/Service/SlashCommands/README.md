# SlashCommands

Reuses registered text commands for Discord slash interactions.

## Overview

- Guild-only restrictions use warning presentation; missing registrations and unexpected execution failures remain errors.
- SlashCommandExecutor resolves the named command, validates guild context, handles deferral, and dispatches through an interaction-backed message wrapper.
- Keep interaction response state in the slash adapter. Commands remain responsible for their ordinary validation, services, and localized outcomes.

## Classes

### SlashCommandExecutor

**File:** `MelodiasMario/Service/SlashCommands/SlashCommandExecutor.cs`

**Purpose:** Adapts slash interactions to registered commands and completes deferred interaction responses.

Guild-only denials, unknown commands, deferred acknowledgements and command exceptions use localized status embeds through `IResponseBuilder`. Normal registered commands retain their shared command pipeline.

**Implements / inherits:** `ISlashCommandExecutor`.

**Methods:**

- `ExecuteAsync` — Executes the command request through the registered command pipeline and completes its response.

```csharp
public Task ExecuteAsync(SlashCommandExecutionRequest request, CancellationToken cancellationToken = default);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await slashCommandExecutor.ExecuteAsync(request, cancellationToken);
```

---

## Related Components

- `MelodiasMario/Service/README.md` — Parent feature overview and neighboring components.
- `MelodiasMario/README.md` — Project setup and architecture.
- `MelodiasMario/Constants/` — Centralizes identifiers used to select localized messages and validation errors.
- `MelodiasMario/Exceptions/` — Defines the common exception boundary and feature-specific failure categories.
- `MelodiasMario/Interface/` — Defines command and adapter boundaries used inside the bot executable.
- `MelodiasMario/Logging/` — Defines typed log messages and reusable scopes for bot operations.
- `MelodiasMario/Startup/DependencyInjection/` — Registers the runtime implementations used by these components.
