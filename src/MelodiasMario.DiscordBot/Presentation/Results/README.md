# Results

Maps command and playback outcomes to localized Discord responses while preserving existing severity and usage guidance.

## Overview

- Present success, warning, error, informational and validation replies.
- Resolve canonical command casing before usage lookup and retain configured-prefix examples.
- Select result titles using localization keys and registered command names.
- Delegate embed construction and transport fallback to their concrete presentation owners.

## Result Presentation

### DiscordResultPresenter

**Purpose:** Owns the related command-outcome presentation operations. It does not execute or confirm a business operation.

**Methods:** `SendValidationErrorAsync`, `SendUsageAsync`, `SendSuccessAsync`, `SendWarningAsync`, `SendErrorAsync`, `SendInfoAsync` and `SendPlaybackResultAsync`.

```csharp
public Task SendPlaybackResultAsync(
    IDiscordMessage message,
    PlaybackControlResult result,
    CancellationToken cancellationToken = default
)
```

**Validation Checks:** Empty validation keys return without a message. Usage keys retain their usage path. Known argument errors retain the explanation followed by usage when the command token exists. Playback failure precedes warning/information/success selection; explicit result title metadata and warning precedence are preserved.

---

### DiscordResponseTitleResolver

**Purpose:** Owns command, severity-specific and outcome-specific title lookup using the existing comparer and key tables.

**Methods:** `GetResponseTitleKey` retains prefix parsing and successful-change versus read-only title selection. `GetStatusTitleKey` retains known outcome mappings and the supplied fallback title.

**Validation Checks:** Source-body parity covers both lookup methods and the unchanged title dictionaries. It does not prove live localization rendering or Discord delivery.

---

## Related Components

- `../Embeds/DiscordEmbedFactory.cs` - owns severity classification and embed bounds.
- `../Messaging/DiscordResponseSender.cs` - owns delivery and fallback.
- `../../Service/Presentation/ResponseBuilder.cs` - retains the existing command-facing response facade.
