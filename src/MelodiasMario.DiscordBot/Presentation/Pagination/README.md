# Pagination

Formats playlist and queue page content without taking ownership of Discord pagination session state.

## Overview

- Preserve stored playlist row order and escaped display titles.
- Preserve queue numbering, track duration formatting and the current-track heading.
- Reuse the existing page loader and forward its cancellation token.

## Page Builders

### PlaylistPageBuilder

**Purpose:** Builds saved-playlist titles and rows through `BuildPlaylistPages`, then delegates page sizing to `DiscordPaginationService.FromItems`.

---

### QueuePageBuilder

**Purpose:** Builds queue rows through `BuildQueuePages`, retaining the existing hour/minute duration formats and prepending the current-track heading on each loaded page.

**Methods:**

```csharp
public PaginationRequest BuildQueuePages(
    ulong guildId,
    IReadOnlyCollection<ILavaLinkTrack> tracks,
    ILavaLinkTrack? current
)
```

**Validation Checks:** Source-body parity covers both page builders and duration formatting. Session authorization, expiry and synchronization remain entirely in the existing pagination service, whose implementation is unchanged by the extraction.

---

## Related Components

- `../../Service/Presentation/DiscordPaginationService.cs` - owns page sizing, message/session state, caller checks, expiry and interaction synchronization.
- `../../Interface/Service/Presentation/Models/PaginationRequest.cs` - existing page-loader contract.
- `../../Service/Presentation/ResponseBuilder.cs` - retains both original page-building entry points.
