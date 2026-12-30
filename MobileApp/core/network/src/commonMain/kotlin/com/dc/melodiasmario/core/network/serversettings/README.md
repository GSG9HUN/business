# serversettings

Uses typed serializable DTOs for GET/POST guild music settings; accepted mutations return the existing BotControlCommand model.

## Overview

`getServerSettings` is the read operation shared by the repository and transport layers. It retains authenticated access and the existing guild settings response.

Platform-independent server music settings contracts for Android and iOS.

## Subfolders

### dto/

**Files:** `ServerSettingsDto.kt`, `ServerRoleDto.kt` and `ServerSettingsChangeDto.kt`.

**Purpose:** `ServerSettingsChange.toDto()` maps the four typed changes to `persistent`, `autoplay`, `voteSkip` and `djRole`. The gateway receives only the applicable value for each change.

---

## Contracts

### Server settings network

**Files:** `ServerSettingsApiService.kt`, `ServerSettingsRemoteDataSource.kt`, `ServerSettingsRemoteDataSourceImpl.kt`, `ServerSettingsDto.kt`, `ServerRoleDto.kt`, `ServerSettingsChangeDto.kt`

**Purpose:** Uses typed serializable DTOs for GET/POST guild music settings; accepted mutations return the existing BotControlCommand model.

## Related Components

- [Server settings feature](../../../../../../../../../../../feature/serversettings/README.md) - Presentation and rendering.
