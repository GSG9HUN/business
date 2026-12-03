# Playlists

The internal playlist repository ports and storage records moved to `src/MelodiasMario.Application/Playlists/` with their CLR namespaces retained.

## Overview

- Contracts no longer owns these internal persistence capabilities.
- Existing durable command payloads remain unchanged.

## Related Components

- `src/MelodiasMario.Application/Playlists/` owns repository ports and immutable storage records.
