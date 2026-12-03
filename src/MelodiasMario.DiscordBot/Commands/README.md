# Commands

Groups prefix-based text commands and slash command adapters.

## Overview

- Routes prefixed messages and slash interactions to shared command implementations.
- Validates command arguments and caller context, delegates work to services, and presents localized outcomes.
- Exposes command descriptions and usage through the command registry and help pipeline.

## Subfolders

### SlashCommands/

Exposes Discord application commands through DSharpPlus command modules.

**Files:**

- `README.md` — Folder overview and navigation to its source components.

**Purpose:** Adapters build SlashCommandExecutionRequest values and delegate to ISlashCommandExecutor, which reuses the registered text command implementation.

---

### TextCommands/

Implements commands selected by the configured message prefix and ICommandRegistry.

**Files:**

- `README.md` — Folder overview and navigation to its source components.

**Purpose:** CommandHandlerService resolves a command, wraps its Discord message, and invokes ExecuteAsync. Commands validate the required user context and delegate to services. Long queue, playlist, help, favorite, lyrics and custom-preset responses use the shared caller-bound button pagination.

---

## Related Components

- `MelodiasMario/README.md` — Parent feature overview and neighboring components.
- `MelodiasMario/Commands/SlashCommands/README.md` — Detailed component contracts and examples for this subfolder.
- `MelodiasMario/Commands/TextCommands/README.md` — Detailed component contracts and examples for this subfolder.
- `MelodiasMario/Startup/DependencyInjection/` — Registers the runtime implementations used by these components.
