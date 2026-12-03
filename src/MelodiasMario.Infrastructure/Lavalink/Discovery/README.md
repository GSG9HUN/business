# Discovery

Adapts the existing Lavalink source, lyrics and recommendation protocols to Discovery ports.

## Overview

- `LavalinkDiscoveryTrackCodec.cs` - encoded-source metadata and playable identity mapping
- `LavalinkDiscoverySourceProvider.cs` - single-track seed loading using the host-resolved search mode
- `LavalinkLyricsProvider.cs` - bot named-client HTTP lyrics and unavailable-status handling
- `LavalinkRecommendationProvider.cs` - bot Spotify radio and YouTube search/mix fallback
- `HttpDiscoveryProvider.cs` - bounded API HTTP transport with exact source-radio support and lazy decoding
- `DiscoveryLyricsMapper.cs` - valid provider text/line extraction

## Related Components

- `../Search/` - existing bounded authenticated HTTP client
- `../../../MelodiasMario.Application/Discovery/` - consumer-owned workflow and provider contracts
