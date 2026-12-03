# BotRuntimeStatus

Defines SDK-independent BotRuntimeStatus storage contracts owned by Application.

## Overview

- `IBotRuntimeStatusRepository` - internal storage contract.
- `BotRuntimeStatusRecord` - internal storage contract.

## Related Components

- `MelodiasMario.Persistence/` - Discovery implementations retain existing transactions and singleton registrations.
- `MelodiasMario.Contracts/` - durable and realtime wire formats remain separate.

The retained runtime status port has no current implementation or DI registration.
