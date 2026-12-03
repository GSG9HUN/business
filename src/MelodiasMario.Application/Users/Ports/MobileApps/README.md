# MobileApps

Contains users mobileapps consumed by the Application workflows.

## Overview

ProfileService keeps identity-only lookup separate from default settings creation. Theme validation precedes language normalization; null patch fields preserve existing values.

## Components

### IMobileAppUserRepository

**Purpose:** /// Defines shared storage operations for mobile app user repository, including caller cancellation and immutable result contracts.
///

**Files:** `IMobileAppUserRepository.cs`

---

### IMobileRealtimeMembershipRepository

**Purpose:** /// Defines shared storage operations for mobile realtime membership repository, including caller cancellation and immutable result contracts.
///

**Files:** `IMobileRealtimeMembershipRepository.cs`

---

## Related Components

- `src/MelodiasMario.Api/Handlers/` - HTTP identity extraction and response mapping.
- `src/MelodiasMario.Persistence/Repositories/` - Existing database adapters and transaction boundaries.
- `src/MelodiasMario.Infrastructure/` - Technical protocol implementations.
