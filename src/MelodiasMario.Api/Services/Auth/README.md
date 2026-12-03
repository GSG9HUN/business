# Auth

Authentication protocol implementations moved to Infrastructure; the API retains HTTP mapping and bearer middleware.

## Overview

- AuthHandler delegates login, exchange, refresh and logout to AuthenticationService.
- The API composition root configures the same options, cache and adapter lifetimes.
- Access-token claims, OAuth URLs, redirects and error envelopes retain their existing format.

## Related Components

- `src/MelodiasMario.Infrastructure/Authentication/` - Token, ticket and OAuth state adapters.
- `src/MelodiasMario.Infrastructure/Discord/OAuth/` - OAuth HTTP adapter and private protocol responses.
- `src/MelodiasMario.Api/Handlers/Auth/` - HTTP authentication mapping.
