# Recovery

Reconciles gateway voice state, durable playback starts, and authenticated Lavalink evidence.

## Overview

- Gateway recovery remains bounded and may preserve an existing player without replay. Independently, `PersistentVoiceRecoveryService` periodically handles remaining music outside that window, including replacement after confirmed cleanup. Remembered notification targets follow observed voice-channel moves.

- Use bounded gateway recovery for non-persistent guilds and pending-start reconciliation before another join.
- Query remote evidence rather than treating SDK registry absence as proof of disconnection.

**Gateway Settings Deadline**

`DiscordPlaybackRecoveryService` applies the configured `PlaybackLifecycleOptions.JoinDeadline` to persistent-voice settings reads in gateway-session and bot voice-state callbacks. Recovery transport retains its independent deadline and generation ownership checks.

## Recovery Services

### Gateway and pending recovery

- Playback.Core/Lifecycle/Internal/DiscordPlaybackRecoveryService owns generation checks and the bounded gateway reconnect window. DiscordVoiceTransport adapts SDK calls.
- PlaybackRecoveryService confirms delayed starts and scans unresolved operations. RecoverPlaybackUseCase reconciles each guild before a fresh join.
- PlaybackRecoveryWorker is the only scheduler. It polls unresolved starts every thirty seconds and runs voice and vote maintenance every five seconds. Each operation completes before the next pass of its kind.

### PlaybackRemoteProbe

**File:** `src/Services/Playback/MelodiasMario.Playback.Infrastructure/Lavalink/Connections/PlaybackRemoteProbe.cs`

**Purpose:** Queries Lavalink REST state to confirm voice identity, pending starts, and expired node sessions.

**Properties:**

```csharp
// The Lavalink node base address derived from the configured host, port, and TLS setting.
public string NodeAddress { get; }
```

**Methods:**

- `IsPlayingAsync` — Checks whether the current guild player has active track playback.

```csharp
public async Task<bool> IsPlayingAsync(
    string sessionId,
    ulong guildId,
    string encodedTrack,
    CancellationToken cancellationToken = default);
```

- `IsSessionGoneAsync` — Checks remote session evidence before treating an old node session as absent.

```csharp
public async Task<bool> IsSessionGoneAsync(string nodeAddress, string sessionId, CancellationToken cancellationToken = default);
```

- `IsVoiceConnectedAsync` — Checks remote connection state against guild, Discord voice session, and available channel identity.

```csharp
public async Task<bool> IsVoiceConnectedAsync(
    string nodeSessionId,
    ulong guildId,
    string discordVoiceSessionId,
    ulong voiceChannelId,
    CancellationToken cancellationToken = default);
```

**Usage:**

The caller supplies the component and argument values used in this example.

```csharp
var result = await playbackRemoteProbe.IsPlayingAsync(sessionId, guildId, encodedTrack, cancellationToken);
```


**Additional methods:**

```csharp
public Task<bool> IsPlayerGoneAsync(
    string nodeSessionId,
    ulong guildId,
    CancellationToken cancellationToken = default);

public Task StartPausedAsync(
    string nodeSessionId,
    ulong guildId,
    string encodedTrack,
    TimeSpan position,
    CancellationToken cancellationToken = default);
```

**Purpose:** Confirm an old player is absent using authenticated session/player evidence, or apply a paused start inside an already bound transport fence. A missing SDK registration alone is not remote evidence. Unknown in-flight starts retain their stronger reconciliation requirements.

---

## Related Components

- `DC bot/Service/Music/Lifecycle/README.md` - Parent lifecycle overview and folder navigation.
- `DC bot/Configuration/PlaybackLifecycleOptions.cs` - Shared join and cleanup deadlines.
- `DC bot/Service/Music/Lifecycle/Models/` - Session, reservation, and recovery data contracts.
- `DC bot/Startup/DependencyInjection/MusicServiceCollectionExtensions.cs` - Runtime registration.
