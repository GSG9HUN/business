# Ports

Contains authentication ports consumed by the Application workflows.

## Overview

AuthenticationService synchronizes user metadata before guild memberships and issues access only after persistence succeeds. Refresh remains a conditional repository rotation; invalid state/ticket/session results are mapped by the host.

## Components

### IAuthenticationTokenService

**Purpose:** Issues access and refresh tokens without exposing their technical representation.

**Files:** `IAuthenticationTokenService.cs`

---

### IAuthTicketStore

**Purpose:** Stores expiring mobile login tickets.

**Files:** `IAuthTicketStore.cs`

---

### IDiscordOAuthProvider

**Purpose:** Resolves Discord authorization without exposing OAuth protocol payloads.

**Files:** `IDiscordOAuthProvider.cs`

---

### IMobileAppSessionRepository

**Purpose:** /// Defines shared storage operations for mobile app session repository, including caller cancellation and immutable result contracts.
///

**Files:** `IMobileAppSessionRepository.cs`

---

### IOAuthStateStore

**Purpose:** Stores expiring OAuth callback state.

**Files:** `IOAuthStateStore.cs`

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
