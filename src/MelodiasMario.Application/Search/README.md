# Search

Owns canonical query validation and capability-based provider search orchestration without HTTP, SDK, options or cache dependencies. Existing public namespaces remain unchanged during the physical layer migration.

## Overview

- Validates provider, kind, trimmed query length/control characters and unsupported continuation tokens in their original order.
- Checks deployment enablement before reserving quota, then reads capabilities before loading results.
- Preserves safe error codes, response record defaults and provider result ordering.
- Delegates node discovery, quotas, HTTP retrieval and source mapping through ISearchProviderGateway.

## Subfolders

### Ports/

Defines the host-facing service and provider boundary.

**Files:** `IMusicSearchService.cs`, `ISearchProviderGateway.cs`.

**Purpose:** Keep provider capability and loading details outside Application.

---

### Models/

Contains immutable capability, result and search-response records.

**Files:** `MusicSearchCapabilityResponse.cs`, `MusicSearchResultResponse.cs`, `MusicSearchResponse.cs`.

**Purpose:** Preserve existing result fields, nullable metadata, limited-result defaults and unsupported pagination.

---

### Errors/

Contains the safe failure contract.

**Files:** `MusicSearchException.cs`.

**Purpose:** Carry the established code, status and optional retry hint without HTTP response types.

---

### Constants/

Defines stable shared search kinds and error/unavailability codes.

**Files:** `MusicSearchConstants.cs`.

**Purpose:** Keep boundary identifiers unchanged across Application and Infrastructure.

---

## Components

### MusicSearchService

**Purpose:** Implements the cohesive query validation and search workflow.

**Methods:**

```csharp
Task<IReadOnlyList<MusicSearchCapabilityResponse>> GetCapabilitiesAsync(CancellationToken cancellationToken);

Task<MusicSearchResponse> SearchAsync(
    string? provider,
    string? kind,
    string? query,
    string? pageToken,
    CancellationToken cancellationToken
);
```

**Validation Checks:**

- Provider identity is resolved before kind/query validation.
- Kind is track or playlist after trimming and invariant lowercase conversion.
- Query is trimmed, contains 2-200 characters and contains no control characters.
- Every non-null continuation token is rejected.
- Disabled providers consume no provider quota; unavailable or unsupported providers retain the original quota-consumption order.

## Related Components

- `src/MelodiasMario.Infrastructure/Lavalink/Search/` - Node discovery, provider transport, quotas and payload mapping.
- `src/MelodiasMario.Api/Services/MusicSearch/` - Composition and HTTP rate limiting.
- `src/MelodiasMario.Api/Handlers/MusicSearch/` - Guild authorization and HTTP error/result mapping.
- `src/MelodiasMario.Contracts/Music/Search/` - Existing provider identities and canonical content URL validation.
