# command

Coordinates editor mutations and confirmed reads.

## Overview

Mutations use runBotCommand and an owner-supplied terminal-completion callback. Reads use runAction, preserve cancellation and reject superseded snapshot requests.

## Subfolders

This package has no subfolders.

## Components

### AudioEffectsCommandHandler

**Files:** `AudioEffectsCommandHandler.kt`

**Purpose:** Mutations use runBotCommand and an owner-supplied terminal-completion callback. Reads use runAction, preserve cancellation and reject superseded snapshot requests.

---

### AudioEffectsReadHandler

**Files:** `AudioEffectsReadHandler.kt`

**Purpose:** Mutations use runBotCommand and an owner-supplied terminal-completion callback. Reads use runAction, preserve cancellation and reject superseded snapshot requests.

## Related Components

- `AudioEffectsViewModel` - Owns session lifecycle, command locks and effect delivery.
- `core:presentation` - Shared resource runners and durable command coordination.
