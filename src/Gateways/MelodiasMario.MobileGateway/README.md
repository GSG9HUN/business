# MelodiasMario.MobileGateway

The gateway exposes the mobile REST API and SignalR hub. It delegates requests to the services that own identity, playback, playlists and discovery.

## Overview

- `MobileApi.Register` connects the gateway workflows to existing service clients.
- Endpoint files configure routes and attach filters. Handlers validate individual requests and invoke workflows. [DomainToHttpMapper](Public/Mapping/DomainToHttpMapper.cs) maps common API failures while handlers retain specialized response bodies.
- The gateway runs in one process with no database. Persistence and transactions belong to the owning services.

## Subfolders

### Constants/

**Files:** [AppConstants.cs](Constants/AppConstants.cs), [GatewayRequestKeys.cs](Constants/GatewayRequestKeys.cs), [IdempotencyKeys.cs](Constants/IdempotencyKeys.cs)

**Purpose:** Share volume limits and queue numbering rules. Keep the guild request key and the idempotency header consistent across handlers and clients. Both mobile commands and queue saves accept a key of up to 128 characters.

---

### Core/

**Files:** [DiscoveryService.cs](Core/Discovery/DiscoveryService.cs), [PlaylistQueryService.cs](Core/Playlists/PlaylistQueryService.cs), [SaveQueuePlaylist.cs](Core/Playlists/SaveQueuePlaylist.cs), [UpdateGuildSettings.cs](Core/GuildSettings/UpdateGuildSettings.cs)

**Purpose:** Coordinate cross-service operations through consumer-owned interfaces. The workflows use shared read projections and durable command replies where applicable. Queue captures and settings edits have local models independent of HTTP.

---

### Infrastructure/Clients/

**Files:** [PlaybackOwnerTransport.cs](Infrastructure/Clients/PlaybackOwnerTransport.cs), [PlaylistClient.cs](Infrastructure/Clients/PlaylistClient.cs), [TrackDiscoveryClient.cs](Infrastructure/Clients/TrackDiscoveryClient.cs), [GuildSettingsOwner.cs](Infrastructure/Clients/GuildSettingsOwner.cs)

**Purpose:** Sign internal requests, translate payloads and validate owner responses. Existing client namespaces remain available to callers. The discovery seed and favorite projections retain their original namespace under `Core/Discovery/Models/`.

---

### Infrastructure/Clients/Constants/

**Files:** [GatewayClientNames.cs](Infrastructure/Clients/Constants/GatewayClientNames.cs), [GatewayClientLimits.cs](Infrastructure/Clients/Constants/GatewayClientLimits.cs), [DiscoveryErrorCodes.cs](Infrastructure/Clients/Constants/DiscoveryErrorCodes.cs), [OwnerRoutes.cs](Infrastructure/Clients/Constants/OwnerRoutes.cs)

**Purpose:** Share HTTP client names, timeouts, response limits and Discovery error codes. Service contracts define shared values such as the maximum Playback batch size.

---

### Handlers/

**Files:** [QueuePlaylistHandlers.cs](Handlers/Playlists/QueuePlaylistHandlers.cs), [DiscoveryHandlers.cs](Handlers/Discovery/DiscoveryHandlers.cs), [GuildSettingsHandlers.cs](Handlers/GuildSettings/GuildSettingsHandlers.cs)

**Purpose:** Handle mobile authorization, request headers and response mapping. Public request and response types remain at the host boundary.

---

### Realtime/

**Files:** [MobileUpdatesHub.cs](Realtime/MobileUpdatesHub.cs), [RealtimeSnapshotProvider.cs](Realtime/Snapshots/RealtimeSnapshotProvider.cs)

**Purpose:** Deliver authorized updates and snapshots to mobile subscribers through `/hubs/mobile`.

---

## Gateway workflows

### SaveQueuePlaylist

**Purpose:** Capture the selected occurrences from Playback and save the ordered result through Playlists. Both calls share the original request identifier. A rejected capture prevents the write.

---

### DiscoveryService

**Purpose:** Capture the current source once for lyrics, recommendations and favorite changes. The service rejects a changed favorite selection and keeps the first occurrence of each recommendation URI.

---

### UpdateGuildSettings

**Purpose:** Check the edit shape before requesting management permission and available roles. The result of submission is a pending command. Playback checks access again when executing it.

---

## Related Components

- [MobileApi.cs](MobileApi.cs) registers clients, adapters, workflows and routes.
- [Service owners](../../Services/) implement commands, persistence and provider operations.
- [Internal HTTP](../../BuildingBlocks/MelodiasMario.InternalHttp/) provides authenticated client configuration.
- [Integration tests](../../../tests/InternalHttp/) exercise mobile responses and owner interactions.
