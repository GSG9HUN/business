# Auth

Maps Discord start/callback, ticket exchange, refresh and logout results to existing HTTP envelopes and mobile redirects.

## Overview

- Delegates application work to AuthenticationService.
- Keeps HTTP identity, response DTOs, error codes and cancellation mapping in the host.

## Components

### AuthHandler

**Purpose:** Maps Discord start/callback, ticket exchange, refresh and logout results to existing HTTP envelopes and mobile redirects.

## Related Components

- `src/MelodiasMario.Application/` - Feature workflow owners.
- `src/MelodiasMario.Api/Endpoints/` - Existing routes and filters.
