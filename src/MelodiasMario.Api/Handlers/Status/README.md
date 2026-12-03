# Status

Maps database health to the existing result envelope, successful numeric 200 payload and DbUnavailable diagnostic message.

## Overview

- Delegates application work to StatusQueryService.
- Keeps HTTP identity, response DTOs, error codes and cancellation mapping in the host.

## Components

### StatusHandler

**Purpose:** Maps database health to the existing result envelope, successful numeric 200 payload and DbUnavailable diagnostic message.

## Related Components

- `src/MelodiasMario.Application/` - Feature workflow owners.
- `src/MelodiasMario.Api/Endpoints/` - Existing routes and filters.
