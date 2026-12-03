# MusicControl

Represents one guild-owned settings row with VoteSkipEnabled defaulting to false and an optional DjRoleId.

## Overview

- Represents one guild-owned settings row with VoteSkipEnabled defaulting to false and an optional DjRoleId.

## Entities

### GuildMusicControlSettingsEntity

**Purpose:** Represents one guild-owned settings row with VoteSkipEnabled defaulting to false and an optional DjRoleId.

**Files:** `GuildMusicControlSettingsEntity.cs`.

## Related Components

- `MelodiasMario.Contracts/Interface/Service/Persistence/MusicControl/` - Shared settings operations.
- `MelodiasMario.Persistence/Db/BotDbContext.cs` - Shared settings storage model.
- `MelodiasMario/Service/Music/Controls/` - Runtime voting, configuration and status.
