# MelodiasMario.Playback.Infrastructure

Implements the external adapters used by the Playback owner. Discord and Lavalink SDK packages belong to this assembly.

## Overview

- The host starts the workers, owns the PostgreSQL lease and composes the services.
- The adapter assembly binds Discord events and slash commands, translates Lavalink types and manages live SDK connections.
- Existing adapter namespaces are retained for source compatibility. The [host forwarding declarations](../MelodiasMario.Playback.Host/Hosting/PlaybackTypeForwards.cs) redirect existing public type references to this assembly.

## Subfolders

### Discord/

**Files:** [DiscordClientEventHandler.cs](Discord/Common/Adapters/DiscordClientEventHandler.cs), [PlaySlashCommand.cs](Discord/Features/Playback/SlashCommands/PlaySlashCommand.cs)

**Purpose:** Adapt gateway events and interactions to playback operations and Discord responses.

---

### Hosting/

**Files:** [VoiceRegistration.cs](Hosting/DependencyInjection/VoiceRegistration.cs), [DiscordServiceCollectionExtensions.cs](Hosting/DependencyInjection/DiscordServiceCollectionExtensions.cs), [SlashCommandServiceCollectionExtensions.cs](Hosting/DependencyInjection/SlashCommandServiceCollectionExtensions.cs)

**Purpose:** Register SDK clients, socket factories and command types in the service collection owned by the host.

---

### Lavalink/

**Files:** [LavalinkAudioEffectsAdapter.cs](Lavalink/AudioEffects/LavalinkAudioEffectsAdapter.cs), [LavalinkPlayerRegistry.cs](Lavalink/Playback/LavalinkPlayerRegistry.cs)

**Purpose:** Resolve player handles, validate connections and translate transport operations to the SDK.

---

### Runtime/

**Files:** [NodeOwnership.cs](Runtime/Music/Lifecycle/Recovery/NodeOwnership.cs), [PersistentVoiceRecoveryService.cs](Runtime/Music/Lifecycle/PersistentVoice/PersistentVoiceRecoveryService.cs), [MobilePlayInput.cs](Runtime/BotControl/MobilePlayInput.cs)

**Purpose:** Coordinate live SDK sessions, validate playback inputs and restore voice connections using the existing recovery and queue workflows.

---

### Clients/

**Files:** [IdentityMembershipClient.cs](Clients/IdentityMembershipClient.cs), [IdentityLanguageTransport.cs](Clients/IdentityLanguageTransport.cs)

**Purpose:** Send authenticated requests to the services that own guild membership and settings.

---

## Related Components

- [Playback.Core](../MelodiasMario.Playback.Core/Lifecycle/) defines the node lease contract and the lifetime of a recovery measurement.
- [Playback.Host](../MelodiasMario.Playback.Host/Owner/PlaybackOwnerHost.cs) supplies the exclusive lease before connecting.
- [Playback.Persistence](../MelodiasMario.Playback.Persistence/Database/RecoveryDbMetrics.cs) records database commands within a measurement scope.
