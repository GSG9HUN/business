# Recommendations

Filters provider candidates while leaving autoplay sessions and enqueue ownership in the bot.

## Overview

- `RecommendationService.cs` - five Discord results after seed/recent/queue exclusions; twenty HTTP source-radio results deduplicated by URI

## Related Components

- `../Ports/` - provider and persistence contracts
- `../Models/` - SDK-independent inputs and results
