# Authentication

Implements token issuance and expiring in-memory login state through Application ports. Existing namespaces remain unchanged during this file migration.

## Overview

- AppTokenService signs 900-second HMAC-SHA256 tokens with unchanged sub, sid and jti claims.
- Refresh tokens remain 64 random bytes represented as Base64, hashed with SHA-256 for persistence.
- AuthTicketStore retains a two-minute TTL and OAuthStateStore retains a five-minute TTL, using the existing shared IMemoryCache registration and removal semantics.
- AppAuthOptions retains the existing signing key, issuer and audience configuration contract.

## Components

### AppTokenService

**Purpose:** Implements IAuthenticationTokenService without HTTP middleware responsibilities.

---

### AuthTicketStore

**Purpose:** Implements IAuthTicketStore for mobile ticket issuance and consumption.

---

### OAuthStateStore

**Purpose:** Implements IOAuthStateStore for callback state creation and validation.

## Related Components

- `src/MelodiasMario.Application/Authentication/` - Login, synchronization and session workflows.
- `src/MelodiasMario.Infrastructure/Discord/OAuth/` - Discord REST OAuth protocol adapter.
- `src/MelodiasMario.Api/Security/Jwt/` - Host bearer validation and hub token extraction.
