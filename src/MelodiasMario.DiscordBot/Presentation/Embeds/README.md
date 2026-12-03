# Embeds

Builds localized Discord embeds and classifies validation outcomes without delivering messages.

## Overview

- Normalize SDK Green, Gold, Red and Azure colors to the existing approved palette.
- Select existing localized labels, titles and optional configured-prefix footers.
- Retain 256-character titles, 4096-character descriptions, 2048-character footers and the 6000-character combined text budget.

## Embed Rendering

### DiscordEmbedFactory

**Purpose:** Owns embed representation and known user-condition warning classification.

**Methods:**

`CreateValidationEmbed(ulong? guildId, string errorKey)` preserves the known warning/error key classifications.

```csharp
public DiscordEmbed CreateEmbed(
    ulong? guildId,
    string description,
    DiscordColor? color = null,
    string? titleKey = null,
    string? footerKey = null
)
```

`CreateEmbed` accepts the existing optional status color, title key and footer key. An absent guild uses the default localization catalog.

**Validation Checks:** Source-body parity against the previous facade covers classification, color normalization, localization and text truncation. Live Discord acceptance is performed separately.

---

## Related Components

- `../Results/DiscordResponseTitleResolver.cs` - selects outcome-specific titles.
- `../Messaging/DiscordResponseSender.cs` - delivers constructed embeds and applies plain-text fallback.
- `../../Service/Presentation/ResponseBuilder.cs` - exposes the original embed construction contract.
