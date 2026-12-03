# Ports

Defines SDK-independent Discovery ports owned by Application.

## Overview

- `IFavoriteRepository.cs` - owner-scoped favorites storage.
- `IDiscoverySettingsRepository.cs` - picker/autoplay preferences.
- `IDiscoveryTrackCodec.cs` - existing encoded provider identities.
- `ILyricsProvider.cs` - raw text and valid lyrics lines.
- `IRecommendationProvider.cs` - ordered candidate loading with host-specific transport policy.

## Related Components

- `../Favorites/` - personal favorite workflows.
- `../Lyrics/` - lyrics fallback.
- `../Recommendations/` - candidate policy without autoplay state.
