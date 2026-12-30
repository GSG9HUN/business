# mapper

Pure audio-effect transformations without Compose or network requests.

## Overview

Profile selection produces `AudioEffectCommand.ApplyProfile` only for built-in profiles. Named presets use separate commands.

Draft mapping preserves operation order and half-decibel precision. `core:network` owns the command syntax.

## Subfolders

This package has no subfolders.

## Components

### AudioEffectsCommandMapper

**Files:** `AudioEffectsCommandMapper.kt`

**Purpose:** Draft mapping preserves operation order and half-decibel precision. `core:network` owns the command syntax.

---

### AudioEffectsSnapshotMapper

**Files:** `AudioEffectsSnapshotMapper.kt`

**Purpose:** Reconciles snapshots with pending edits. An EQ-only readback preserves unrelated draft changes.

## Related Components

- `AudioEffectsViewModel` - Owns session lifecycle, command locks and effect delivery.
- `core:presentation` - Shared resource runners and durable command coordination.
