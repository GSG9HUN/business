# Phase 04 — Identity authentication

Base: a7ccaeda3590fdb583531d4a877224594b456e48; merged PR #103 and successful [migration checks](https://github.com/GSG9HUN/business/actions/runs/47447754951).

## Active execution path

The existing five routes under /api/auth still map to AuthHandler. Each handler now calls one Identity Core use case: StartDiscordLoginUseCase, CompleteDiscordLoginUseCase, ExchangeAuthTicketUseCase, RefreshSessionUseCase or LogoutUseCase. The public request/response types, route names, result mapper, redirect URL construction and JWT validation pipeline stay in the legacy API until gateway cutover.

Core owns the workflows and technology-independent ports/models. OAuth HTTP calls, JWT signing, state/ticket caches and their configuration have physically moved from API/Services/Auth into Identity.Infrastructure; no duplicate implementation remains. The legacy API composes the new components with LegacyAuthSessionRepository and LegacyLoginUserRepository in DC bot.Persistence. Those two temporary adapters reuse existing repositories; existing EF SQL, conditional refresh rotation, revocation, transaction and membership write implementation are unchanged. The Identity API remains inactive and is not a second token issuer or session writer.

## Compatibility

- OAuth authorization scope identify guilds, callback query, state lifetime 5 minutes, ticket lifetime 2 minutes, cache key prefixes, cryptographic token formats.
- Profile upsert, default settings, visible guild synchronization then ticket issuance. The provider parses Discord IDs before persistence; malformed guild identifiers now fail before user/profile writes rather than after them.
- Mobile JWT HS256, existing issuer/audience/signing key, sub/sid/jti, 900-second lifetime and existing API 30-second clock skew. Refresh uses 64 random bytes, Base64 and uppercase SHA-256 hexadecimal hash; session validity 30 days, rotation must match stored hash, unexpired and unrevoked.
- Unknown or invalid ticket/refresh remains 401; invalid OAuth state remains 400; successful logout remains 204 even when no session exists.
- State and ticket consumption now uses a shared singleton lock per store, correcting the existing read/remove race within one process. This does not provide distributed single-use guarantees. Before multiple replicas or Identity cutover, use a single active auth owner and coordinate draining in-flight callbacks/tickets, or implement an atomic distributed store. Never dual-write sessions or duplicate signing ownership.
- Logout still revokes the refresh session; the existing public JWT validation does not consult the session repository per request. Do not claim immediate invalidation of already-issued access tokens. Review that security contract and revocation behavior before gateway cutover.
- No new public/internal business endpoints or public token exchange. No secret values added, no production Compose or database migration, no MobileApp change.

## Verification

New Identity test project exercises each use case, single-use cache concurrency, conditional rotation, JWT claims/signature/lifetime, refresh token hash and Discord HTTP mapping using test doubles. Legacy API tests assert 401 and the existing session response type. An isolated PostgreSQL integration test verifies that two concurrent rotations of the same hash have exactly one winner, the previous/losing hashes cannot be found, and a revoked session cannot rotate. It uses the unchanged repository through the new adapter and a disposable EF-created schema, not a production database. CI includes the new test project and existing formatter/build/tests, EF and Docker checks; no live Discord or DB cutover verification. The local author environment lacks .NET and Docker. Existing phase 00 manual runtime evidence is still unverified.

Compared to the roadmap file map, public gateway route/DTO relocation and Identity internal HTTP endpoints/contracts are deliberately deferred to phase 06/27: there is no safe active owner database yet. The session persistence implementation remains in the legacy repository until phase 06; the new port is named IAuthSessionRepository and token port ITokenService for clarity. Phase 05 moves users/guilds/profile and phase 06 owns actual Identity storage and cutover. Rollback by reverting all changes in this PR together; no database changes. Verify pending OAuth flows on deployment; cache state remains process-local.
