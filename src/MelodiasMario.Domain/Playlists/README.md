# Playlists

Defines pure saved-playlist naming rules without storage or transport dependencies.

## Overview

- Names are trimmed before validation.
- A valid trimmed name contains 1 to 64 characters and no carriage return or line feed.
- Invalid non-null input still returns its trimmed value; null returns an empty value.

## Validation

### PlaylistNameValidator

**Purpose:** Apply the existing naming rules consistently across transports.

**Methods:**

```csharp
public static bool TryNormalize(string? playlistName, out string normalizedName);
```

**Usage:**

```csharp
if (!PlaylistNameValidator.TryNormalize("  Favorites  ", out var normalizedName))
{
    return;
}
```

**Validation Checks:**

- Trimming uses the existing `string.Trim()` behavior.
- Length and newline checks are unchanged from the Contracts implementation.
- Database uniqueness and authorization remain the caller's responsibility.

---

## Related Components

- `../../API/Handlers/Playlists/` - HTTP consumers.
- `../../MelodiasMario/Service/Music/PlaylistService/` - bot playlist consumers.
- `../../MelodiasMario/Service/BotControl/PlaylistBotControlHandler.cs` - durable import validation.
