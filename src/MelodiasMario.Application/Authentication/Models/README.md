# Models

Contains authentication models consumed by the Application workflows.

## Overview

AuthenticationService synchronizes user metadata before guild memberships and issues access only after persistence succeeds. Refresh remains a conditional repository rotation; invalid state/ticket/session results are mapped by the host.

## Components

### AuthenticationSession

**Purpose:** Carries issued mobile session tokens and the client expiry metadata.

**Files:** `AuthenticationSession.cs`

---

### DiscordLoginGuild

**Purpose:** Carries resolved guild membership while deferring identifier parsing until user synchronization completes.

**Files:** `DiscordLoginGuild.cs`

---

### DiscordLoginIdentity

**Purpose:** Carries resolved Discord identity and memberships for mobile account synchronization.

**Files:** `DiscordLoginIdentity.cs`

---

### MobileAppSessionRecord

**Purpose:** /// Carries immutable mobile app session values across the shared storage or mobile-command boundary.
///

**Files:** `MobileAppSessionRecord.cs`

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
