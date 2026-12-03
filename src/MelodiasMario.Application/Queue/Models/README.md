# Models

Carries the two existing repository projections without HTTP or SDK types.

## Overview

- `QueueReadSnapshot.cs` - Carries the two existing repository projections without HTTP or SDK types.

- IQueueReader and IQueueRepository resolve the same QueueRepository singleton.
- SQL, transaction boundaries and playback claim ownership are unchanged.
- GetSnapshotAsync reads the waiting queue before display history, as the original API did.

## Related Components

- `src/MelodiasMario.Persistence/Repositories/Queue/` - existing storage implementation.
- `src/MelodiasMario.Api/Handlers/Queue/QueueHandlers.cs` - authorization and HTTP mapping.
