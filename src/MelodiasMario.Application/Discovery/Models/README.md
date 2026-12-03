# Models

Defines SDK-independent Discovery models owned by Application.

## Overview

- `FavoriteTrackRecord.cs` - persisted user-owned favorite.
- `FavoritePage.cs` - rows, page and total count.
- `DiscoveryTrack.cs` - SDK-independent encoded-source metadata.
- `LyricsDocument.cs` - optional provider text and valid lines.
- `RecommendationIdentity.cs` - recent source/display exclusions.

## Related Components

- `../Favorites/` - personal favorite workflows.
- `../Lyrics/` - lyrics fallback.
- `../Recommendations/` - candidate policy without autoplay state.
