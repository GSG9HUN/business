# Discovery

Implements personal favorite and discovery preference persistence using DbContext.

## Overview

`FavoriteRepository.FindByTrackKeyAsync` performs an owner/source lookup using the existing composite identity index, allowing the mobile heart to load status without scanning the full personal collection.

- Enforce user ownership in favorite reads, removals and playback lookup.
- Use serializable retry for concurrent favorite saves and preference creation.
- Preserve unrelated guild, playlist and mobile data.

## Repositories

### DiscoveryContentRegistration

Local mode wires Discovery Core to the legacy favorite repository and read-only provider. Remote mode registers only the signed content client. Neither mode retries a failed write through the other store.

### FavoriteRepository

**Purpose:** `AddAsync` returns the existing user/source favorite or inserts one; `GetAsync` and `RemoveAsync` include both user ID and favorite ID; `ListAsync` returns ten entries per page ordered by stable ID. `CountAsync` returns the owner-scoped total without loading track records. No saved-favorite count cap is introduced.

**Validation Checks:** Favorite IDs alone never authorize another user's record. The unique source key and transaction retry handle concurrent duplicate saves.

---

### DiscoverySettingsRepository

Guild autoplay uses `GetAutoplayAsync` and `SetAutoplayAsync`.

### LegacySearchSettingsRepository

The local picker adapter reads and writes personal preferences only while remote picker routing is disabled. Missing rows read false.

## Related Components

- `DC bot.Contracts/Interface/Service/Persistence/Discovery/` - Guild autoplay storage interface.
- `DC bot.Persistence/Entities/Discovery/` - Rows and keys.
- `DC bot/Service/Music/Discovery/` - Runtime command behavior and process-local budgets.
