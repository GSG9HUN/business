# Authentication

Owns mobile Discord login, ticket exchange, refresh rotation and logout workflows.

## Overview

AuthenticationService synchronizes user metadata before guild memberships and issues access only after persistence succeeds. Refresh remains a conditional repository rotation; invalid state/ticket/session results are mapped by the host.

## Subfolders

### Models/

Groups authentication models responsibilities.

**Files:**

- `AuthenticationSession.cs`
- `DiscordLoginGuild.cs`
- `DiscordLoginIdentity.cs`
- `MobileAppSessionRecord.cs`

**Purpose:** Keep workflow, ports and data contracts under their consuming feature.

---

### Ports/

Groups authentication ports responsibilities.

**Files:**

- `IAuthenticationTokenService.cs`
- `IAuthTicketStore.cs`
- `IDiscordOAuthProvider.cs`
- `IMobileAppSessionRepository.cs`
- `IOAuthStateStore.cs`

**Purpose:** Keep workflow, ports and data contracts under their consuming feature.

---

## Components

### AuthenticationService

**Purpose:** Owns mobile login synchronization, session issuance, refresh rotation and revocation.

**Files:** `AuthenticationService.cs`

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
