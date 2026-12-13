# Music Service Unit Tests

This folder contains unit tests for music playback services.

## Coverage

- `MusicQueueServiceTests.cs` verifies queue persistence boundaries and track serialization behavior.
- `LavaLinkServiceTests.cs` verifies facade delegation and queue-start orchestration.
- `PlaybackRequestServiceTests.cs` verifies play request loading, queueing, and error handling.
- `TrackPlaybackServiceTests.cs` verifies playback of loaded tracks and queued tracks.
- PlaybackContinuationTests covers completion, concurrent skip, stale attempts, unknown stops and queue selection.
- MusicControlSettingsTests covers requester and DJ access, unique votes, thresholds and departures.
- `CurrentTrackServiceTests.cs` verifies current-track state serialization and parsing boundaries.
- `LavalinkNodeConnectionServiceTests.cs` verifies node startup and failure mapping.
- `PlaybackEventHandlerServiceTests.cs` verifies track-ended handler registration and cleanup.
- `TrackFormatterServiceTests.cs` and `TrackNotificationServiceTests.cs` verify presentation-facing music helpers.

## Subfolders

### PlayerConnection/

Player connection tests cover voice join validation, join readiness retry, stale player cleanup, cancellation, and existing-player validation.

### PlaybackControl/

Playback control tests cover pause, resume, skip, and leave behavior.

### Playlist/

Playlist tests cover saved playlist creation, mutation, query behavior, track loading, and result mapping.

### ProgressiveTimer/

Progressive timer tests cover now-playing timer start, pause/resume, stop, and lifecycle behavior through deterministic ticker fakes.

## Run

```bash
dotnet test "DC bot tests/DC bot tests.csproj" --filter "FullyQualifiedName~Service.Music"
```

## Playlist URL Regression Coverage

`Playlist/PlaylistServiceTrackUriTests.cs` verifies distinct resolved URLs during multi-track import, song additions by URL and search text, missing resolved URIs, and retention of serialized track identifiers.

## Playlist Cancellation

Playlist mutation test setups include the cancellation parameter on SavePlaylistAsync and AddSongToPlaylistAsync.
