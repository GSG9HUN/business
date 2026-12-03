# Profile

Extracts the Discord subject and maps typed profile/settings results. Avatar CDN formatting and validation error messages remain in the API.

## Overview

- Delegates application work to ProfileService.
- Keeps HTTP identity, response DTOs, error codes and cancellation mapping in the host.

## Components

### ProfileHandler

**Purpose:** Extracts the Discord subject and maps typed profile/settings results. Avatar CDN formatting and validation error messages remain in the API.

## Related Components

- `src/MelodiasMario.Application/` - Feature workflow owners.
- `src/MelodiasMario.Api/Endpoints/` - Existing routes and filters.
