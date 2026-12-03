# MusicSearch

Composes the search Application service and Infrastructure adapters while retaining HTTP request-rate limiting in the API.

## Overview

- Binds MusicSearch options and preserves LAVALINK_HOSTNAME, LAVALINK_SECURED, LAVALINK_PORT and LAVALINK_PASSWORD overrides.
- Preserves HTTP(S) base-address validation, timeout range 1-30 seconds and MaxResults range 1-20.
- Registers transient typed LavalinkSearchClient, ISearchProviderGateway/LavalinkSearchGateway and IMusicSearchService/MusicSearchService; MusicSearchQuota remains singleton and the existing shared IMemoryCache is required.
- Disables redirects and typed HTTP loggers, keeps eight connections per server and uses caller-linked adapter timeouts.
- Retains the music-search policy: subject-claim partitions or anonymous fallback, 60 requests per minute, no queued permits, HTTP 429 with Retry-After 60 and SearchRateLimited response.

## Components

### MusicSearchRegistration

**Purpose:** Owns host options, transport composition and authenticated endpoint rate limiting.

**Methods:**

```csharp
IServiceCollection AddMusicSearch(IServiceCollection services, IConfiguration configuration);
```

**Usage:**

```csharp
services.AddMemoryCache();
services.AddMusicSearch(configuration);
```

## Related Components

- `src/MelodiasMario.Application/Search/` - Query validation, result records, safe errors and provider port.
- `src/MelodiasMario.Infrastructure/Lavalink/Search/` - HTTP, capabilities, payload mapping and quota adapters.
- `src/MelodiasMario.Api/Handlers/MusicSearch/` - Guild authorization and HTTP error/result mapping.
- `src/MelodiasMario.Api/Responses/MusicSearch/` - Host-local safe error response.
