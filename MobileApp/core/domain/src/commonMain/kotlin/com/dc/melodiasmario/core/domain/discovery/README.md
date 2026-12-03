# discovery

Authorized discovery and personal-favorite operations.

## Overview

Discovery page reads accept DiscoverySection from core:model. Current favorite status has a separate operation and never appears as a discovery tab. Use cases return Flow<Resource<DiscoveryPage>> or Flow<Resource<Unit>> and propagate cancellation; no HTTP path string belongs to the domain.

## Subfolders

### usecase/

**Files:**

- `usecase/GetDiscoveryUseCase.kt`
- `usecase/GetCurrentFavoriteUseCase.kt`
- `usecase/SaveCurrentFavoriteUseCase.kt`
- `usecase/RemoveFavoriteUseCase.kt`

**Purpose:** Discovery page reads accept DiscoverySection from core:model. Current favorite status has a separate operation and never appears as a discovery tab. Use cases return Flow<Resource<DiscoveryPage>> or Flow<Resource<Unit>> and propagate cancellation; no HTTP path string belongs to the domain.

---

## Components

### DiscoveryRepository

**Files:** `DiscoveryRepository.kt`

**Purpose:** Discovery page reads accept DiscoverySection from core:model. Current favorite status has a separate operation and never appears as a discovery tab. Use cases return Flow<Resource<DiscoveryPage>> or Flow<Resource<Unit>> and propagate cancellation; no HTTP path string belongs to the domain.

---

### GetDiscoveryUseCase

**Files:** `usecase/GetDiscoveryUseCase.kt`

**Purpose:** Discovery page reads accept DiscoverySection from core:model. Current favorite status has a separate operation and never appears as a discovery tab. Use cases return Flow<Resource<DiscoveryPage>> or Flow<Resource<Unit>> and propagate cancellation; no HTTP path string belongs to the domain.

---

### GetCurrentFavoriteUseCase

**Files:** `usecase/GetCurrentFavoriteUseCase.kt`

**Purpose:** Discovery page reads accept DiscoverySection from core:model. Current favorite status has a separate operation and never appears as a discovery tab. Use cases return Flow<Resource<DiscoveryPage>> or Flow<Resource<Unit>> and propagate cancellation; no HTTP path string belongs to the domain.

---

### SaveCurrentFavoriteUseCase

**Files:** `usecase/SaveCurrentFavoriteUseCase.kt`

**Purpose:** Discovery page reads accept DiscoverySection from core:model. Current favorite status has a separate operation and never appears as a discovery tab. Use cases return Flow<Resource<DiscoveryPage>> or Flow<Resource<Unit>> and propagate cancellation; no HTTP path string belongs to the domain.

---

### RemoveFavoriteUseCase

**Files:** `usecase/RemoveFavoriteUseCase.kt`

**Purpose:** Discovery page reads accept DiscoverySection from core:model. Current favorite status has a separate operation and never appears as a discovery tab. Use cases return Flow<Resource<DiscoveryPage>> or Flow<Resource<Unit>> and propagate cancellation; no HTTP path string belongs to the domain.

## Related Components

- core:model - Shared sections and result types.
- core:data - Authenticated repository implementation.
- feature:currenttrack:presentation - Uses GetCurrentFavoriteUseCase.
