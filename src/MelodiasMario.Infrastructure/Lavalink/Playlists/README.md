# Playlists

Adapts Lavalink source resolution and encoded metadata to Application playlist ports.

## Overview

- `PlaylistTrackLoader` implements `IPlaylistTrackProvider` with the process-owned `IAudioService` and canonical search-mode resolver supplied by composition.
- Tracks preserve the existing `LavalinkTrack.ToString()` encoded identity and source-mode names; no player or session registry is created.
- `PlaylistSnapshotTrackDecoder` implements `IPlaylistSnapshotTrackDecoder` without network access, preserving null-on-invalid decoding and nonnegative saturated duration seconds.
- Cancellation reaches provider I/O; playlist transaction handling stays in Persistence.

## Related Components

- `../../../MelodiasMario.Application/Playlists/Ports/` owns the implemented capabilities.
- `../../../MelodiasMario.DiscordBot/Startup/DependencyInjection/` supplies the existing audio service and search resolver.
- `../../../MelodiasMario.Api/Handlers/Playlists/` maps queue snapshot outcomes after authorization.
