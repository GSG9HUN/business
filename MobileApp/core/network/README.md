# network

Kotlin Multiplatform HTTP services, remote data sources, and serialization DTOs
used by the application data layer.

## Overview

`OperationHeaders.kt` adds `X-Operation-Id` to POST, PUT, PATCH and DELETE requests. The Ktor client reuses the current `OperationContext` or creates a fresh UUID for a standalone write. Logging masks this header. Guild and user event DTOs map the optional `originOperationId`. Legacy events have a null origin.

Discovery sections remain typed from UI events through domain and data using the shared core:model DiscoverySection. DiscoverySectionApiMapper alone defines the three HTTP view paths in core:network. CurrentTrack reads current-favorite identity through GetCurrentFavoriteUseCase, independently of discovery tabs.

`AudioEffectCommandApiMapper` converts typed edits to API strings for both live changes and preset saves. The HTTP request DTOs retain their string lists.

Audio-effect snapshots carry numeric gainDb bands in 0.5 dB increments. `AudioEffectsDto` delegates built-in filters to `AudioFiltersDto`. `AudioEqualizerMapper` validates `gainDb` values and converts legacy native gains to bounded half-decibel steps. Native JSON and logarithmic legacy conversion stay at this transport boundary.

PlaybackStatusDto maps additive nullable skipVoteCount and skipVotesRequired fields from REST and realtime playback snapshots without inventing default counts.

The serversettings transport maps typed `ServerSettingsChange` values to `ServerSettingsChangeDto` and uses explicit DTOs for confirmed preferences and Discord roles. It does not parse JSON manually.

Discovery transport follows the existing API-service/remote-data-source pattern. DiscoveryApiService deserializes `DiscoveryPageDto`, `DiscoveryTrackDto` and `TimedLyricLineDto`. DiscoveryRemoteDataSourceImpl calls their domain mappings. A missing `lines` field defaults to an empty list so older gateways can still send plain lyrics. No discovery JsonObject parsing remains. Four DTO test cases are unimplemented commonTest scaffolds.

`AudioEffectApiService.saveAudioEffectPreset` uses the dedicated POST `/guilds/{guildId}/playback/audio-effects/presets` with `SaveAudioEffectPresetRequestDto`. It is separate from effect application; the server rejects save operations sent to the application endpoint.

`AudioEffectApiService.getAudioEffects` and `applyAudioEffects` use GET/POST `/guilds/{guildId}/playback/audio-effects`. `AudioEffectsDto` maps the confirmed Lavalink built-in filter map into SDK-independent settings; null means unsynchronized. A bounded `commands` batch returns durable command acceptance, not audio completion. GET also pages guild presets and reports the cached Manage Server permission; the bot rechecks live permissions before save/delete.

`CurrentTrackApiService.setVolume` posts `SetVolumeRequestDto(volumePercent)` to `/guilds/{guildId}/playback/volume`. HTTP acceptance returns a durable command, while terminal completion is observed separately. `PlaybackStatusDto.volumePercent` is nullable and defaults to unknown for older servers; successful snapshots map confirmed server output to the domain and UI.

- Typed HTTP services and remote data sources for authenticated application operations.
- Serialization DTOs and realtime transport adapters shared through the data layer.
- Platform HTTP clients configured through the existing dependency injection modules.

`commonMain` depends on `core:common` and `core:model` plus Ktor, serialization, coroutines, and Koin. The data layer consumes its remote data sources; network code does not depend on `core:data` or `core:domain`. Gradle configures Android, `iosArm64`, and `iosSimulatorArm64` targets, with platform-specific transport adapters in their own source sets.

## Subfolders

### src/commonMain/kotlin/com/dc/melodiasmario/core/network/discovery/

**Files:**

- DiscoveryApiService.kt
- DiscoveryRemoteDataSource.kt
- DiscoveryRemoteDataSourceImpl.kt
- dto/DiscoveryPageDto.kt
- dto/DiscoveryTrackDto.kt
- dto/TimedLyricLineDto.kt

**Purpose:** Typed discovery HTTP transport and DTO-to-model mapping, with no presentation dependency.

---

### src/commonMain/

HTTP services, remote data source contracts and implementations, serializable DTOs, DI registration, and realtime contracts.

**Files:**

- [`PlaylistsApiService.kt`](src/commonMain/kotlin/com/dc/melodiasmario/core/network/playlist/PlaylistsApiService.kt)
- [`CreatePlaylistFromTracksRequestDto.kt`](src/commonMain/kotlin/com/dc/melodiasmario/core/network/playlist/dto/CreatePlaylistFromTracksRequestDto.kt)
- [`MobileRealtimeClient.kt`](src/commonMain/kotlin/com/dc/melodiasmario/core/network/realtime/MobileRealtimeClient.kt)
- [`NetworkModule.kt`](src/commonMain/kotlin/com/dc/melodiasmario/core/network/di/NetworkModule.kt)

**Purpose:** HTTP services, remote data source contracts and implementations, serializable DTOs, DI registration, and realtime contracts.

---

### src/androidMain/

Android implementation of the realtime client; Gradle provides OkHttp and SignalR dependencies.

**Files:**

- [`MobileRealtimeClient.android.kt`](src/androidMain/kotlin/com/dc/melodiasmario/core/network/realtime/MobileRealtimeClient.android.kt)

**Purpose:** Android implementation of the realtime client; Gradle provides OkHttp and SignalR dependencies.

---

### src/iosMain/

iOS implementation of the realtime client; Gradle provides the Darwin HTTP engine.

**Files:**

- [`MobileRealtimeClient.ios.kt`](src/iosMain/kotlin/com/dc/melodiasmario/core/network/realtime/MobileRealtimeClient.ios.kt)

**Purpose:** iOS implementation of the realtime client; Gradle provides the Darwin HTTP engine.

---

### src/commonTest/

Shared HTTP adapter tests and test scaffolds using existing Kotlin test, coroutine test, and Ktor mock dependencies.

**Files:**

- [`HttpClientTest.kt`](src/commonTest/kotlin/com/dc/melodiasmario/core/network/client/HttpClientTest.kt)
- [`PlaylistArtworkApiServiceTest.kt`](src/commonTest/kotlin/com/dc/melodiasmario/core/network/playlisttrack/PlaylistArtworkApiServiceTest.kt)

**Purpose:** Shared HTTP adapter tests and test scaffolds using existing Kotlin test, coroutine test, and Ktor mock dependencies.

---

## Components

### MobileRealtimeClient

**Purpose:** Both platforms pass queue and playback deltas through `MobileRealtimeEventDecoder`. Android registers Gson JSON elements with the Microsoft client. The Darwin client supplies the JSON invocation argument. `QueueDeltaDto` contains one `QueueListDeltaDto` for each of the waiting and display lists.

**Methods:** `observeGuild` accepts the current topics and pending recovery requests. One writer serializes `UpdateSubscriptionsAsync` and `RequestSnapshotAsync` calls. Each recovery request supplies the joined guild ID and exactly one topic. A successful invocation acknowledges scheduling. Only an accepted reset clears the request.

---

### AudioEffectApiService

**Purpose:** Owns audio-effect HTTP requests with dedicated DTOs and remote data-source contracts in the `audioeffect` package. The current-track transport remains responsible for playback controls.

---

### CurrentTrackApiService

**Purpose:** Accepts an absolute seek through `POST /guilds/{guildId}/playback/seek`, with `positionSeconds` and `expectedPlaybackOperationId`. Non-success HTTP status is surfaced as a failure; HTTP acceptance is tracked separately from terminal bot completion. Playback-track DTOs map `isSeekable` and `playbackOperationId`; missing fields default to disabled seeking.

---

### PlaylistsApiService

**Purpose:** `PlaylistsApiService.createPlaylistFromTracks` sends one authenticated POST to
`/guilds/{guildId}/playlists/from-queue`. The request contains `playlistName`,
ordered `trackUrls`, and matching `queueItemIds`. Duplicate URLs are retained.

The backend validates guild ownership and every stored occurrence, then creates
metadata and tracks in one transaction with the configured limits. It returns
201 with a `PlaylistDto`-compatible summary. Validation errors return 400;
name conflicts and the guild playlist cap return 409. No individual add-track
requests or external source lookups are performed by this flow.

**Methods:**

- `getPlaylists` retrieves guild playlists with an authenticated GET and no request body.
- `setArtwork` sends a separate PATCH with a nullable artwork URL.
- `createPlaylistFromTracks` submits the captured URLs and occurrence IDs as one request.

**Validation Checks:**

Run the following command from the MobileApp root.

Build the Android app with
`./gradlew.bat :androidApp:assembleDebug '-Pkotlin.incremental=false'`.
This verifies compilation, not successful playlist persistence.

---

### QueueDto

**Purpose:** Staging HTTP client and artwork contracts coexist with the from-queue snapshot endpoint. QueueDto maps waiting and display tracks separately; playlist retrieval has no artwork argument or request body.

---

### createHttpClient and NetworkModule

**Purpose:** The module uses Koin registration and a shared Ktor client configuration with JSON serialization. Authorization headers are sanitized in HTTP logging. Shared configuration enables `expectSuccess`, so non-success HTTP responses throw before success-body parsing, including requests without response bodies. `StatusApiService` explicitly disables this validation and maps status codes to availability; transport errors still propagate. Resource-returning domain use cases map exceptions to `Resource.Error` while preserving coroutine cancellation.

HTTP calls use the declared Ktor parameter names for URLs, headers, and request bodies. Flow emission and parsing calls also use named arguments where supported. Platform SDK callbacks and Java APIs keep their required signatures and positional arguments.

---

## Related Components

- [core:data](../data): authenticated repository implementations.
- [core:domain](../domain): repository contracts and use cases.
- [core:model](../model): application models mapped from network DTOs.
