# Authentication migration

The OAuth, token and cache implementations have moved to `src/Services/Identity/MelodiasMario.Identity.Infrastructure/Authentication`. Authentication workflows live in `MelodiasMario.Identity.Core/Authentication/UseCases`; the legacy AuthHandler preserves the public HTTP contract until gateway cutover. See `docs/architecture/IdentityAuthenticationMigration.md`.
