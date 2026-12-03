# Response

Contains Discord OAuth response contracts used by DiscordOAuthService.

## Overview

- Preserves token, user and guild JSON names received from Discord REST.
- Guild permission values accept numeric strings as before.
- Discord bearer tokens remain server-side and are separate from mobile application tokens.

## Related Components

- `src/MelodiasMario.Infrastructure/Discord/OAuth/` - Parent OAuth protocol adapter.
