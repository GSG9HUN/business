# realtime

Shared Kotlin Multiplatform code for connection ownership, event routing and visible screen subscriptions.

## Overview

All runtime logic lives in `commonMain`. Android and iOS share the same policies. Feature presentation modules inject event sources through Koin. Collecting a flow creates demand. Cancelling its collector releases that demand.

A single `RealtimeSession` belongs to the singleton `RealtimeRepositoryImpl`. User topics join the active guild subscription. The last registered guild selects the active guild. For the same account and guild, the transport applies topic changes on the existing connection. An update failure reconnects with the latest selection. Reconnecting creates new revision checkpoints. A change of authentication generation closes expired subscriptions.

## Screen subscriptions

| Destination | Event source | What it observes | Disconnected fallback |
| --- | --- | --- | --- |
| Current Track | `PlayerRealtime` | Favorites, live effects and server preferences | 30 s |
| Discovery | `PlayerRealtime` | Favorites and music summary changes. The feature decides when the summary is open. | 30 s |
| Guild selector | `GuildSelectorRealtime` | Guild list and access changes for the signed-in user | 60 s |
| Playlists | `PlaylistsRealtime` | Guild playlist changes, including wildcard resets | 30 s |
| Playlist tracks | `PlaylistTrackRealtime` | The selected playlist and wildcard resets. Deletion remains distinct from refresh. | 15 s |
| Server settings | `ServerSettingsRealtime` | Server preferences after the local operation finishes | 30 s |
| Audio effects | `AudioEffectsRealtime` | Live sound, presets and synchronization events | 5 s |
| Queue | `PlaybackRealtime` through the monitor | Playback, volume, queue and bot status | 15 s shared |
| Foreground notification alone | `PlaybackRealtime` through the monitor | Playback and volume | 15 s shared |

Current Track, Discovery, Audio Effects and Server Settings also consume the shared playback monitor. Current Track, Discovery, Queue, Audio Effects, Playlist Tracks and Server Settings supply `CommandRealtime.events` to the command coordinator. Command results must survive a pending screen refresh. They are collected separately without conflation.

### Foreground notifications

**Purpose:** `ObserveRealtimeNoticesUseCase` observes accepted events through the active session. `RealtimeNotices.kt` maps the business name to Hungarian and English resources. The following 34 names have foreground feedback. The mobile app uses 24 SignalR targets to transport 38 business and command names. Snapshot and delta targets can carry different operations in `eventName`.

| Topic | Business events | Delivery |
| --- | --- | --- |
| Playback | `PlaybackSnapshotChanged`, `CurrentTrackChanged`, `PlaybackStarted`, `PlaybackPaused`, `PlaybackResumed`, `PlaybackRestarted`, `PlaybackStopped`, `PlaybackPreviousStarted`, `RepeatModeChanged`, `PlaybackPositionChanged`, `PlaybackLoadFailed` | Snapshot or validated delta. Load failures use error feedback. |
| Volume | `VolumeChanged` | Confirmed volume update |
| Queue | `QueueSnapshotChanged`, `QueueItemsAdded`, `QueueItemRemoved`, `QueueCleared`, `QueueShuffled`, `QueueItemMoved`, `QueueItemClaimed` | Snapshot or validated queue change |
| BotStatus | `GuildBotStatusChanged`, `BotJoinedVoiceChannel`, `BotLeftVoiceChannel`, `BotVoiceUserCountChanged` | Guild status update |
| AudioEffects | `AudioEffectsChanged`, `AudioEffectPresetsChanged` | Sound or preset invalidation |
| Settings | `ServerSettingsChanged` | Guild preferences invalidation |
| Playlists | `PlaylistCreated`, `PlaylistUpdated`, `PlaylistDeleted`, `PlaylistTracksChanged` | Independent playlist revisions. The wildcard baseline is silent. |
| Favorites | `FavoritesChanged` | Per-revision account change |
| Guilds | `GuildListChanged`, `GuildMembershipChanged`, `GuildAccessChanged` | One account notification per observed revision batch |

**Validation Checks:**

- `BotControlCommandCreated`, `BotControlCommandStarted`, `BotControlCommandSucceeded` and `BotControlCommandFailed` belong to the initiating feature. They do not create a second generic notification.
- Playback and Playlists store `originOperationId` with each mobile change. The gateway forwards it on snapshots and deltas. The mobile reducers replace the previous origin even when the new value is null. Stream versions still validate state independently.
- Discovery keeps the most recent 32 favorite origins per user, including null entries for unrelated changes. The gateway publishes them in revision order. A gap beyond the retained history generates one additional uncorrelated invalidation. An initial baseline or a revision rollback resets state silently.
- A later command or queue update can advance the guild head without superseding a playback snapshot. A newer playback revision still requires recovery. Initial captures, reset snapshots and rejected deltas do not create notices. Recovery restores current state without replaying every missed change.
- Notifications here are in-app toasts. A local success can suppress one equivalent event with the same operation ID. Other clients, Discord, failed operations and events without an origin remain visible. The Android media notification has a separate lifecycle.

## Subfolders

### session/

**Files:** `RealtimeSession.kt`, `RealtimeSubscriptions.kt`, `RealtimeSubscriptionRegistry.kt`, `RealtimeConnectionManager.kt`, `RealtimeEventTopic.kt`, `RealtimeRevisions.kt`, `RealtimeTarget.kt`, `RealtimeSubscription.kt`

**Purpose:** Combine active topics, route events per subscriber, reject older revisions within one stream and retry transport failures. The repository obtains credentials for each attempt. Accepted audio effect events invalidate outstanding reads before delivery to observers.

---

### events/

**Files:** `GuildEvents.kt`, `MusicStatusEvents.kt`, `MusicStatusRefreshQueue.kt`, `PlaylistEvents.kt`, `UserEvents.kt`

**Purpose:** Keep low-level filters internal. Each player screen queues effects and settings invalidations independently for its selected guild. Playlist version tracking belongs to one collector. A reset may start a lower version sequence.

---

### screen/

**Files:** `PlayerRealtime.kt`, `CommandRealtime.kt`, `GuildSelectorRealtime.kt`, `PlaylistsRealtime.kt`, `PlaylistTrackRealtime.kt`, `PlaylistDetailChange.kt`, `AudioEffectsRealtime.kt`, `ServerSettingsRealtime.kt`

**Purpose:** Select topics and expose the flows listed above. Screen-specific UI decisions and draft state stay in the feature.

---

### lifecycle/

**Files:** `VisibleRealtimeEvents.kt`, `RealtimeRefreshObserver.kt`

**Purpose:** Cancel upstream waits on hide and restrict periodic reads to disconnected sessions. Returning to a visible screen can request an immediate refresh. Streams receiving a gateway reset skip the extra reconnect read.

---

### playback/

**Files:** `PlaybackRealtime.kt`, `PlaybackAudience.kt`, `PlaybackDeltaReducer.kt`, `QueueDeltaReducer.kt`, `RealtimeDeltaValidator.kt`, `DeltaDecision.kt`

**Purpose:** Share one playback subscription. Screen demand takes priority over notification demand. No observers means no playback subscription.

**Validation Checks:** Each authenticated connection owns separate playback and queue baselines. Only the next stream revision may modify a baseline. Each queue projection carries the desired ID order and changed records. Both projections must validate before publication. Duplicate IDs, unknown occurrences and version gaps request a fenced reset for that topic. Other streams continue while it is pending. Repeated invalid changes share one request. A missing reset is retried after 30 seconds.

**Usage:** Collect the existing monitor state. Pending REST targets are scoped to one account and guild and survive a change of audience. A REST read merges newer confirmed events before publishing its result.

---

### di/

**Files:** `RealtimeModule.kt`

**Purpose:** Register event sources through the component scan included by `CoreModule`.

## Related Components

- `:core:realtime` uses `:core:domain` for observation use cases and `:core:model` for public event types.
- `:core:data` adapts [network](../network/README.md) and authentication to the session. The monitor merges REST and realtime data there.
- [Presentation](../presentation/README.md) receives typed command events without depending on the realtime module.
- `commonTest` contains planned test cases. The new scaffolds throw `NotImplementedError` until implemented.
