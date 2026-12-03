# musicstatus

Reads server preferences, then confirmed audio filters. Both must succeed and sound settings must be present before success is emitted. Any read failure emits an error without partial data; cancellation propagates and a failed first read prevents the second.

## Overview

Platform-independent contracts used by the music information panel without introducing UI dependencies.

## Subfolders

### usecase/

**Files:** GetMusicStatusUseCase.kt

**Purpose:** Resource-flow reads of confirmed status data.

---

## Components

### GetMusicStatusUseCase

**Files:** usecase/GetMusicStatusUseCase.kt

**Purpose:** Reads server preferences, then confirmed audio filters. Both must succeed and sound settings must be present before success is emitted. Any read failure emits an error without partial data; cancellation propagates and a failed first read prevents the second.

## Related Components

- [Server settings](../../../../../../../../../../../feature/serversettings/README.md) - Shared status presentation.
