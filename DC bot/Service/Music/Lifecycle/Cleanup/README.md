# Cleanup

Settles disconnected or invalid players through the existing ownership-aware cleanup workflow.

## Overview

- Separate local invalidation, subscriptions, stop, remote disconnect, and persistence outcomes.
- Retain enabled persistent-voice checkpoints and keep uncertain remote starts fenced.

## Cleanup Services

### LavalinkCleanupAdapter

Executes bounded unsubscribe, effects reset, stop, disconnect and persistence phases. Playback.Core/Lifecycle/Internal/PlaybackCleanupService verifies node evidence before releasing pending operations and deciding whether to preserve the checkpoint. A missing player alone cannot prove a disconnect.

### VoiceLifecycleTransport

Binds cleanup to the captured player handle. CleanupDisconnectedPlayerUseCase observes late completion even when the join caller stops waiting.

## Related Components

- `DC bot/Service/Music/Lifecycle/README.md` - Parent lifecycle overview and folder navigation.
- `DC bot/Configuration/PlaybackLifecycleOptions.cs` - Shared join and cleanup deadlines.
- `DC bot/Service/Music/Lifecycle/Models/` - Session, reservation, and recovery data contracts.
- `DC bot/Startup/DependencyInjection/MusicServiceCollectionExtensions.cs` - Runtime registration.
