# Models

The existing playlist facade result models moved to `src/MelodiasMario.Application/Playlists/Models/Results/` with their CLR namespaces and member shapes retained.

## Overview

- Operation status enums retain their values.
- Import results retain the committed snapshot count without a second database read.
- The delegating bot facade consumes the Application-owned results.

## Related Components

- `src/MelodiasMario.Application/Playlists/Models/Results/` owns these internal models.
