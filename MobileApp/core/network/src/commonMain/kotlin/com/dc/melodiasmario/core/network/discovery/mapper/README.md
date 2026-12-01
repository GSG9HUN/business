# mapper

Discovery HTTP endpoint mapping.

## Overview

Exhaustively maps the three shared DiscoverySection values to their unchanged lowercase HTTP path segments. It is internal to core:network; callers never serialize enum names or own endpoint spelling.

## Subfolders

This package has no subfolders.

## Components

### DiscoverySectionApiMapper

**Files:** `DiscoverySectionApiMapper.kt`

**Purpose:** Exhaustively maps the three shared DiscoverySection values to their unchanged lowercase HTTP path segments. It is internal to core:network; callers never serialize enum names or own endpoint spelling.

## Related Components

- core:model DiscoverySection - Semantic input.
- DiscoveryApiService - Applies the path mapping at the HTTP request boundary.
