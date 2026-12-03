# Discovery

Owns SDK-independent favorite, lyrics and recommendation workflows without live autoplay state.

## Overview

- `Favorites/` - owner-scoped reads, additions and removals using the existing source hash
- `Lyrics/` - provider text followed by valid-line fallback
- `Recommendations/` - Discord history/queue exclusions and separate HTTP source-radio read limits
- `Ports/` - storage, codec and provider contracts
- `Models/` - immutable encoded-source metadata and page/lyrics projections

## Related Components

- `../Search/` - provider search orchestration
- `../../MelodiasMario.Infrastructure/Lavalink/Discovery/` - host-selected provider implementations
