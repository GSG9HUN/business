# OAuth

Implements Discord OAuth REST operations without depending on either host or Persistence.

## Overview

- DiscordOAuthService implements IDiscordOAuthProvider using the existing factory-managed typed HttpClient.
- Authorization preserves identify and guilds scopes and configured redirect URIs.
- ResolveCodeAsync exchanges a code, fetches the current user, then fetches guilds with caller cancellation.
- Protocol response DTOs remain in Infrastructure; Application receives identity and membership records.
- DiscordOAuthOptions preserves ClientId, ClientSecret, RedirectUri and AndroidRedirectUri configuration keys.

## Subfolders

### Discord/

Contains the JSON response contracts deserialized by the provider.

**Files:** `Discord/Response/DiscordTokenResponse.cs`, `Discord/Response/DiscordUserResponse.cs`, `Discord/Response/DiscordGuildResponse.cs`.

**Purpose:** Preserve Discord JSON property names and numeric-string permissions parsing at the protocol boundary.

---

## Related Components

- `src/MelodiasMario.Application/Authentication/` - Account synchronization and session workflows.
- `src/MelodiasMario.Api/Hosting/DependencyInjection/` - Typed client and options composition.
