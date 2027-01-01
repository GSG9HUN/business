# Models

Wire payloads used by the private Identity API for mobile gateway requests and responses.

## Overview

- Keep the existing JSON fields and numeric status values independent of Core models.
- Preserve null session and profile results inside the shared `IdentityReply<T>` envelope.
- Treat omitted or null fields in `SettingsChange` as unchanged.

## Gateway payloads

### SessionReply

**Purpose:** Return the access and refresh tokens with their lifetime and expiry.

### UserReply and ProfileReply

**Purpose:** Return identity metadata alone or with a `SettingsReply` projection.

### SettingsChange and SettingsUpdateReply

**Purpose:** Accept a partial update and return the numeric outcome with optional preferences.

### GuildReply and GuildDetailReply

**Purpose:** Project visible memberships and the outcome of an individual guild lookup.

## Related Components

- [IdentityEndpoints.cs](../IdentityEndpoints.cs) binds signed requests and wraps replies.
- [IdentityPayloadMapper.cs](../IdentityPayloadMapper.cs) translates between gateway payloads and Core models.
- [Identity.Contracts](../../MelodiasMario.Identity.Contracts/) owns shared transport envelopes.
