# Lyrics

Selects provider lyrics text with valid-line fallback, preserving unavailable outcomes.

## Overview

- `LyricsService.cs` - uses ILyricsProvider and propagates caller cancellation

## Related Components

- `../Ports/` - provider and persistence contracts
- `../Models/` - SDK-independent inputs and results
