# Search

Implements Lavalink discovery, authenticated HTTP retrieval, deployment options, fixed-window budgets and safe provider result mapping. Retained namespaces preserve existing host configuration imports.

## Overview

- LavalinkSearchGateway implements ISearchProviderGateway and caches node source/plugin metadata for thirty seconds.
- The cache key remains the tuple of typeof(MusicSearchService) and the configured BaseAddress; current provider rollout settings are evaluated independently of cached node metadata.
- Missing passwords return unavailable capabilities without upstream I/O. Track/playlist requests retain the same encoded identifier and Lavalink v4 paths.
- Transport limits remain two MiB, JSON depth 32, caller-linked configured timeout, and bounded 1-3600 second Retry-After hints.
- Provider quotas remain 120 requests per minute per provider, with the separate node-info partition and no queued permits.

## Components

### LavalinkSearchGateway

**Purpose:** Combines deployed provider switches with node sources and LavaSearch plugin availability.

**Methods:**

```csharp
Task<IReadOnlyList<MusicSearchCapabilityResponse>> GetCapabilitiesAsync(CancellationToken cancellationToken);
Task<MusicSearchResponse> SearchAsync(
    MusicSearchProvider source,
    string kind,
    string query,
    bool canEnqueue,
    CancellationToken cancellationToken
);
```

**Validation Checks:** Node sourceManagers and plugins must be arrays; source names must be strings. Enqueue permission, playlist search and unavailable reasons retain their original ordering.

---

### LavalinkSearchClient

**Purpose:** Sends authenticated, size-limited requests and returns an owned JsonDocument or null for HTTP 204.

**Methods:**

```csharp
Task<JsonDocument?> GetAsync(string relativePath, CancellationToken cancellationToken);
```

**Validation Checks:** Caller cancellation propagates; owned timeout, HTTP authentication/failure/rate-limit and malformed JSON retain their existing safe errors. Redirects and HTTP client loggers remain disabled by host composition.

---

### MusicSearchResultMapper

**Purpose:** Validates provider payloads, deduplicates identifiers with ordinal comparison, retains source ordering and stops at MaxResults.

**Methods:**

```csharp
MusicSearchResponse Map(
    JsonElement root,
    MusicSearchProvider provider,
    string kind,
    bool canEnqueue,
    int maxResults
);
```

**Validation Checks:** Provider URLs use the existing canonical allowlist. Artwork accepts HTTPS without credentials, custom ports, local hosts or IP literals. Stream/playlist duration and item counts retain nullable bounded conversions; missing canonical URLs disable enqueue without dropping valid results.

---

### MusicSearchOptions and MusicSearchProviderOptions

**Purpose:** Preserve BaseAddress, Password, TimeoutSeconds, MaxResults and per-provider Enabled, PlaylistSearch, CanEnqueue and UnavailableReason configuration.

**Properties:** Default base address is http://localhost:2333/, timeout 10 seconds, MaxResults 20 and provider keys use ordinal case-insensitive comparison. Missing provider settings remain disabled defaults.

---

### MusicSearchQuota and NodeInfo

**Purpose:** Own process-wide fixed-window provider partitions and immutable cached node source/plugin metadata. MusicSearchQuota retains disposal of its owned limiter.

## Related Components

- `src/MelodiasMario.Application/Search/` - Query validation, result records and safe failure contracts.
- `src/MelodiasMario.Api/Services/MusicSearch/` - Options, typed HTTP client and DI lifetimes.
- `src/MelodiasMario.Contracts/Music/Search/` - Provider source prefixes and canonical content URL rules.
