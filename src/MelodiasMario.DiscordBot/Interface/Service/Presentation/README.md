# Presentation

Defines localized success, warning, error, validation and usage responses.

## Overview

- BuildPlaylistPages and BuildQueuePages return formatted pagination requests without sending messages or creating a pagination dependency cycle. Playlist rows use order/title only.

- CreateEmbed renders status labels separately from titles and normalizes the approved status palette. Help renders prefix/slash guidance as separate blocks and omits the alias section; transport ownership remains unchanged.

- ResponseBuilder presents translated messages as status-colored Discord embeds, with bounded plain-text fallback on delivery failure.
- Caller cancellation is supported where the underlying boundary allows it.
- Keep localization arguments separate from cancellation tokens. Playback side effects belong to music services, not response formatting.
- `IHelpResponseBuilder` separates help metadata, typed navigation and V2 layout from entry-point validation and message lifetime. `SendHistoryAsync` keeps batch formatting in `IResponseBuilder`.

## Subfolders

### Models/

Carries read-only pagination requests and formatted page content.

**Files:**

- `PaginationPage.cs`
- `PaginationRequest.cs`
- `HelpResponse.cs`, `HelpCommandMetadata.cs`, `HelpNavigationState.cs`
- `HelpCategory.cs`, `HelpView.cs`, `HelpNavigationAction.cs`

**Purpose:** Separates generic page values/loaders and typed help state from Discord interaction ownership.

---

## Interfaces

### IResponseBuilder

**File:** `MelodiasMario/Interface/Service/Presentation/IResponseBuilder.cs`

**Purpose:** Defines the response builder boundary so callers are independent of its concrete implementation.

**Methods:**

```csharp
DiscordEmbed CreateEmbed(
    ulong? guildId,
    string description,
    DiscordColor? color = null,
    string? titleKey = null,
    string? footerKey = null);
```

Creates presentation for callers that own a channel send, interaction response or component message. The caller retains delivery, acknowledgement and cancellation ownership. `CreateValidationEmbed` shares the warning/error classification with command validation. `SendInfoAsync` presents read-only information; `SendPlaybackResultAsync` respects a result's informational and partial-success metadata.

**Methods:**

- `SendErrorAsync` — Sends a localized error response with formatting arguments.

```csharp
Task SendErrorAsync(IDiscordMessage message, string localizationKey, CancellationToken cancellationToken, params object[] args);
```

- `SendErrorAsync` — Sends a localized error response with formatting arguments.

```csharp
Task SendErrorAsync(IDiscordMessage message, string localizationKey, params object[] args);
```

- `SendSuccessAsync` — Sends a localized success response with formatting arguments.

```csharp
Task SendSuccessAsync(IDiscordMessage message, string localizationKey, params object[] args);
```

- `SendSuccessAsync` — Sends a localized success response with formatting arguments.

```csharp
Task SendSuccessAsync(IDiscordMessage message, string localizationKey, CancellationToken cancellationToken, params object[] args);
```

- `SendUsageAsync` — Sends localized usage guidance for the requested command.

```csharp
Task SendUsageAsync(IDiscordMessage message, string commandName, CancellationToken cancellationToken = default);
```

- `SendValidationErrorAsync` — Sends a localized user-validation error for the command message.

```csharp
Task SendValidationErrorAsync(IDiscordMessage message, string errorKey, CancellationToken cancellationToken = default);
```

**Additional methods:** `SendWarningAsync`. See the source and its XML contracts for the complete parameter lists.

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
await responseBuilder.SendErrorAsync(message, localizationKey, cancellationToken, args);
```

---

### IHelpResponseBuilder

**Purpose:** Creates localized help views, validates navigation against the captured catalog and renders Components V2 without sending messages.

**Methods:**

```csharp
HelpResponse? Create(ulong guildId, string? commandName, CancellationToken cancellationToken = default);
HelpResponse? Navigate(
    HelpResponse response,
    HelpNavigationAction action,
    string? selection,
    CancellationToken cancellationToken = default);
DiscordMessageBuilder BuildMessage(HelpResponse response, string componentPrefix, bool expired);
```

---

## Related Components

- `MelodiasMario/Interface/Service/README.md` — Parent feature overview and neighboring components.
- `MelodiasMario/README.md` — Project setup and architecture.
- `MelodiasMario/Interface/Discord/` — Abstracts the Discord message, channel, guild, member, user, and voice-state values consumed by commands.
- `MelodiasMario/Startup/DependencyInjection/` — Registers the runtime implementations used by these components.
