# PlaylistServiceInterface

The existing playlist service contract and result models moved physically to Application with their CLR namespaces retained.

## Overview

- `IPlaylistService` now resides in `src/MelodiasMario.Application/Playlists/Ports/`.
- Status enums and result DTOs reside in `src/MelodiasMario.Application/Playlists/Models/Results/` with unchanged public members and values.
- `ImportPlaylistWithCountAsync` still reports the committed snapshot count without a second database read.
- The bot `PlaylistService` remains a delegating facade over Application-owned query and mutation services.

## Related Components

- `src/MelodiasMario.Application/Playlists/` owns the internal facade contract and workflows.
- `src/MelodiasMario.DiscordBot/Service/Music/PlaylistService/` retains the implementation facade.
