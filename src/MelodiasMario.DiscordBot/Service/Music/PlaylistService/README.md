# PlaylistService

Retains the Discord playlist facade while Application owns saved playlist workflows.

## Overview

- `PlaylistService.cs` implements the unchanged `IPlaylistService` contract by delegating every operation to Application query, metadata mutation or track mutation services.
- Result models and repository ports now reside physically in `MelodiasMario.Application/Playlists/` with their existing CLR namespaces.
- Provider access and identity decoding reside in the Infrastructure Lavalink adapter; no playlist rules remain duplicated in this facade.
- Playback queue execution remains in its existing bot owner; this migration introduces no session registry or transaction boundary.

## Related Components

- `../../../../MelodiasMario.Application/Playlists/` owns canonical workflows and internal ports.
- `../../../../MelodiasMario.Infrastructure/Lavalink/Playlists/` owns provider SDK access.
- `../../../Startup/DependencyInjection/` composes singleton workflow helpers and the facade.
