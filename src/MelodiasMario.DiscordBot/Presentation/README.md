# Presentation

Owns Discord response rendering and delivery components used by the existing `IResponseBuilder` compatibility facade. These components do not execute playback workflows or own interaction sessions.

## Overview

- Build localized severity embeds within existing Discord text limits and the approved palette.
- Resolve command and outcome titles using stable localization keys.
- Present validation, usage and playback outcomes with the established cancellation and fallback behavior.
- Format queue and playlist rows while retaining the existing pagination session owner.

The extraction source is `../Service/Presentation/ResponseBuilder.cs`. The destination files below retain only Discord SDK, localization, command registry, settings and existing presentation-model dependencies inside the bot assembly. They add no project references or business-layer SDK dependencies. Roll back this unit by restoring the original facade implementation and constructor, removing these six component files and their concrete singleton registrations, and rebuilding the bot; no schema or wire rollback is required.

## Subfolders

### Embeds/

**Files:** `DiscordEmbedFactory.cs`.

**Purpose:** Owns validation severity classification, guild-localized labels and bounded embed text.

---

### Messaging/

**Files:** `DiscordResponseSender.cs`.

**Purpose:** Owns embed delivery, bounded plain-text fallback, cancellation propagation and the existing logging category.

---

### Results/

**Files:** `DiscordResultPresenter.cs`, `DiscordResponseTitleResolver.cs`.

**Purpose:** Maps localized command results to their existing titles and severity, including validation usage guidance.

---

### Pagination/

**Files:** `PlaylistPageBuilder.cs`, `QueuePageBuilder.cs`.

**Purpose:** Formats page content without introducing another message/session store, expiry timer or interaction gate.

---

## Related Components

- `../Service/Presentation/ResponseBuilder.cs` - retains the original interface, colors and four-argument constructor; delegates to these components. Its extended constructor accepts the shared composition instances.
- `../Service/Presentation/DiscordPaginationService.cs` - remains the sole pagination session, caller-bound interaction, synchronization and expiry owner.
- `../Service/Presentation/HelpResponseBuilder.cs` - retains help metadata and V2 layout behavior.
- `../Interface/Service/Presentation/IResponseBuilder.cs` - unchanged consumer contract.
