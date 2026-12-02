# serversettings

Coordinates authenticated reads and durable command acceptance through Flow<Resource<T>>, preserving coroutine cancellation.

## Overview

`getServerSettings` is the read operation shared by the repository and transport layers. It retains authenticated access and the existing guild settings response.

Platform-independent server music settings contracts for Android and iOS.

## Subfolders

### usecase/

**Files:** `GetServerSettingsUseCase.kt` and `UpdateServerSettingsUseCase.kt`.

**Purpose:** Resource-flow operations without UI or transport dependencies.

---

## Contracts

### Server settings domain

**Files:** `ServerSettingsRepository.kt`, `GetServerSettingsUseCase.kt`, `UpdateServerSettingsUseCase.kt`

**Purpose:** Coordinates authenticated reads and durable command acceptance through Flow<Resource<T>>, preserving coroutine cancellation.

## Related Components

- [Server settings feature](../../../../../../../../../../../feature/serversettings/README.md) - Presentation and rendering.
