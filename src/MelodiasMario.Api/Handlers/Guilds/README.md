# Guilds

Maps visible guilds and bot presence. Single-guild lookup preserves not-found before membership/premium checks. List responses retain all persisted visible memberships.

## Overview

- Delegates application work to GuildQueryService and GuildAccessService.
- Keeps HTTP identity, response DTOs, error codes and cancellation mapping in the host.

## Components

### GuildHandler

**Purpose:** Maps visible guilds and bot presence. Single-guild lookup preserves not-found before membership/premium checks. List responses retain all persisted visible memberships.

## Related Components

- `src/MelodiasMario.Application/` - Feature workflow owners.
- `src/MelodiasMario.Api/Endpoints/` - Existing routes and filters.
