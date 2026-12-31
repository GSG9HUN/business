# curve

Predefined bass equalizer curves shared by editing and confirmed-profile recognition.

## Overview

The pure generator returns fifteen floating-point EQ gains with the existing whole-decibel voicings for off, low, medium and high bass levels. The first six gains follow the selected predefined curve; the remaining nine are zero. Unsupported levels retain the existing failure behavior.

## Subfolders

This package has no subfolders.

## Components

### createBassEqualizerCurve

**Files:** `BassEqualizerCurves.kt`

**Purpose:** Creates one predefined curve for bass levels 0, 2, 4 or 5.

**Usage:**

```kotlin
val bassCurve = createBassEqualizerCurve(decibels = 2)
```

## Related Components

- `AudioEffectsProfileMapper` - Recognizes confirmed built-in profiles using the same curves.
- `AudioEffectsViewModel` - Updates the local EQ draft.
- `AudioEffectsBasicSection` - Displays the matching bass selection.
