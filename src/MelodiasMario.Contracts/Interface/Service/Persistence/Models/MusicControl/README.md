# MusicControl

Carries immutable VoteSkipEnabled and DjRoleId values across the shared persistence boundary without Discord SDK dependencies.

## Overview

- Carries immutable VoteSkipEnabled and DjRoleId values across the shared persistence boundary without Discord SDK dependencies.

## Models

### GuildMusicControlSettingsRecord

**Purpose:** Carries immutable VoteSkipEnabled and DjRoleId values across the shared persistence boundary without Discord SDK dependencies.

**Files:** `GuildMusicControlSettingsRecord.cs`.

## Related Components

- `MelodiasMario.Contracts/Interface/Service/Persistence/MusicControl/` - Shared settings operations.
- `MelodiasMario.Persistence/Db/BotDbContext.cs` - Shared settings storage model.
- `MelodiasMario/Service/Music/Controls/` - Runtime voting, configuration and status.
