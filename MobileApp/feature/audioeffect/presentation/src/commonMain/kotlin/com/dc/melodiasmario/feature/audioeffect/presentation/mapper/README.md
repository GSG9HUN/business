# mapper

Pure audio-effect transformations without Compose or network requests.

## Overview

Profile application maps the shared enum to the existing backend commands. Custom and Unknown produce no built-in command; custom preset names use a separate customPresetCommand function.

Command mapping preserves backend operation order and whole-decibel EQ commands. Snapshot mapping keeps dirty drafts and their retained confirmed profile.

## Subfolders

This package has no subfolders.

## Components

### AudioEffectsCommandMapper

**Files:** `AudioEffectsCommandMapper.kt`

**Purpose:** Command mapping preserves backend operation order and whole-decibel EQ commands. Snapshot mapping keeps dirty drafts and their retained confirmed profile.

---

### AudioEffectsSnapshotMapper

**Files:** `AudioEffectsSnapshotMapper.kt`

**Purpose:** Command mapping preserves backend operation order and whole-decibel EQ commands. Snapshot mapping keeps dirty drafts and their retained confirmed profile.

## Related Components

- `AudioEffectsViewModel` - Owns session lifecycle, command locks and effect delivery.
- `core:presentation` - Shared resource runners and durable command coordination.
