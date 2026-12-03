# Queue

Coordinates read-only queue projections while preserving mutation and claim ownership.

## Overview

- `Queries/QueueQueryService.cs` - Coordinates read-only queue projections while preserving mutation and claim ownership.
- `Ports/IQueueReader.cs` - Coordinates read-only queue projections while preserving mutation and claim ownership.
- `Models/QueueReadSnapshot.cs` - Coordinates read-only queue projections while preserving mutation and claim ownership.

- IQueueReader and IQueueRepository resolve the same QueueRepository singleton.
- SQL, transaction boundaries and playback claim ownership are unchanged.
- GetSnapshotAsync reads the waiting queue before display history, as the original API did.

## Related Components

- `src/MelodiasMario.Persistence/Repositories/Queue/` - existing storage implementation.
- `src/MelodiasMario.Api/Handlers/Queue/QueueHandlers.cs` - authorization and HTTP mapping.
