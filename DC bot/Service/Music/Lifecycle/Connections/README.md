# Connections

Joins or resolves Lavalink players and waits for validated voice readiness.

## Overview

Successful newly established joins persist their observed player output percentage under the current session mutation fence before publishing connected voice status. This initializes mobile volume from acknowledged runtime state, including restored recovery volume and neutral fresh joins.

- Joins or validates guild voice players and establishes usable session ownership.
- Coordinates bounded retries, readiness checks and confirmed audio restoration.

## Connection Services

### PlayerConnectionService

**File:** `DC bot/Service/Music/Lifecycle/Connections/PlayerConnectionService.cs`

**Purpose:** Resolves and validates players while observing late joins and coordinating failed-join cleanup.

Successful fresh or reused-player joins record voice/text recovery destinations in `GuildPlaybackSessions`. Join validation checks registered player identity and voice readiness; deadlines, late completion observation and failed-join cleanup bound the operation. The SDK receives normalized output gain, with 1 representing 100%.

Join validation restores acknowledged output and then confirmed filters before publishing a usable replacement session. Restoration failure follows failed-join cleanup. Fresh joins after explicit leave start at 100% with neutral effects.

**Implements / inherits:** `IPlayerConnectionService`.

**Methods:**

- `TryGetAndValidateExistingPlayerAsync` — Resolves and validates the existing player without creating a voice connection.

```csharp
public async Task<(
    IDiscordMessage message,
    IDiscordChannel? channel,
    CancellationToken cancellationToken = default);
```

- `TryJoinAndValidateAsync` — Joins or resolves the voice player and waits for readiness within the caller's join deadline.

```csharp
public async Task<(
    IDiscordMessage message,
    IDiscordChannel? channel,
    CancellationToken cancellationToken = default);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
var result = await playerConnectionService.TryGetAndValidateExistingPlayerAsync(message, channel, cancellationToken);
```

**Behavior:** A caller deadline stops waiting but does not prove that the SDK join had no remote effect. Late completion is observed and failed or superseded players are cleaned up through the lifecycle coordinator.

---

### PlayerConnectionRetryPolicy

Playback Infrastructure owns the readiness loop in `src/Services/Playback/MelodiasMario.Playback.Infrastructure/Lavalink/Connections/PlayerConnectionRetryPolicy.cs`. The Lavalink adapter supplies the joined player, validation callback and deadline. Core verifies the binding again after restoring audio.

The bot keeps Discord member and channel access in `DiscordVoiceContextProvider` alongside the legacy interfaces.

## Related Components

- `DC bot/Service/Music/Lifecycle/README.md` - Parent lifecycle overview and folder navigation.
- `DC bot/Configuration/PlaybackLifecycleOptions.cs` - Shared join and cleanup deadlines.
- `DC bot/Service/Music/Lifecycle/Models/` - Session, reservation, and recovery data contracts.
- `DC bot/Startup/DependencyInjection/MusicServiceCollectionExtensions.cs` - Runtime registration.
