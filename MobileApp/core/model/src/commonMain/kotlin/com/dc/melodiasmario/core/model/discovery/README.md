# discovery

Shared discovery view identities and result models.

## Overview

Defines semantic recommendations, favorites and lyrics views without HTTP spelling, Compose or presentation dependencies. Result models are shared across Android and iOS.

## Subfolders

This package has no subfolders.

## Components

### DiscoverySection

**Files:** `DiscoverySection.kt`

**Purpose:** Defines semantic recommendations, favorites and lyrics views without HTTP spelling, Compose or presentation dependencies. Result models are shared across Android and iOS.

---

### DiscoveryPage

**Files:** `DiscoveryPage.kt`, `TimedLyricLine.kt`

**Purpose:** Holds a single discovery result. Lyrics keep the complete `text`, the source `trackUri` when available and chronological `lines` with millisecond offsets. An empty list selects plain text.

---

### DiscoveryTrack

**Files:** `DiscoveryTrack.kt`

**Purpose:** Defines semantic recommendations, favorites and lyrics views without HTTP spelling, Compose or presentation dependencies. Result models are shared across Android and iOS.

## Related Components

- core:domain - Typed discovery contracts and use cases.
- core:network - Maps semantic sections to HTTP endpoint paths.
