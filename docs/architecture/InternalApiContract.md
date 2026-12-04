# Phase 02 — internal communication and security foundation

Base: fba31938127a90005d2a781d4684d885f5767fc0, merged PR #101; its migration CI succeeded. Runtime behavior of the legacy application remains unchanged.

## Implemented

- Four owner services accept opt-in, read-only `GET /internal/v1/probe` (204) and `GET /internal/v1/probe/guilds/{guildId}` (204 for matching signed actor scope, otherwise 403). Missing/invalid/expired/wrong audience credentials return 401. Disabled hosts expose neither route. Readiness is still 503.
- Standard ASP.NET Core JWT bearer validation (HS256, issuer bound to exactly its configured key, audience bound to target, 60s maximum issued lifetime, 5s clock skew). No public token accepted as internal credentials. Explicit allowlists: Playback accepts mobile-gateway; Playlists/Discovery accept mobile-gateway and playback; Identity accepts mobile-gateway, playback, playlists and discovery. Unconfigured callers are denied.
- Signed actor_id and guild_id are optional as a pair; never derived from X-Actor-Id or X-Guild-Id headers. The scoped probe verifies only the delegated claim, not actual guild membership. Real owner endpoints MUST separately authorize the operation and current membership/premium/resource ownership; live Discord voice/DJ authorization stays in Playback. No role claims are trusted here.
- Four typed gateway probe clients with a five-second timeout, three-second connect timeout, no redirects, no cookies, no automatic retry; caller cancellation propagates; network failure, timeout, 401/403/404/409/503 are distinguished. Only 204 is success. No mutation endpoints or public gateway proxy are introduced.
- Correlation ID is a bounded validated GUID, generated if missing/invalid; Activity trace flows through standard HTTP instrumentation. Logs contain correlation/status, not bearer tokens or request bodies; client header logging is redacted. Do not enable PII/identity-model token logging.
- Single reusable technical library MelodiasMario.InternalHttp. Core, Contracts and Persistence cannot reference it; it cannot reference service projects. Architecture checks updated accordingly. No common business DLL. Concrete provider-specific DTO/error contracts belong to their owner when its real endpoints are implemented.
- Integration tests invoke all four actual owner registration/mapping classes with ASP.NET TestServer and exercise the typed client error/cancellation paths. A typed Playback client also authenticates against the real owner registration in-process. The tests verify a synthetic scope, not real resource authorization. No real credentials or production DB.

## Configuration and activation

Default is off. Each receiver uses InternalAuth:Enabled and InternalAuth:Callers:<caller>, where the latter is a base64-encoded random key of at least 32 bytes. Provision a unique key per directed caller→audience pair; never reuse public JWT signing keys or share a global internal key. Only the two parties receive their key. Reject duplicate keys within a receiver and across gateway targets. Store outside source control, restrict access and plan coordinated rotation (overlapping key rotation is not implemented). Never expose a receiver port externally. Use TLS on non-local traffic; private networking alone is not encryption. A short-lived token is replayable until expiry: mutation endpoints require independent durable idempotency. Do not log tokens or export real config.

Gateway: InternalClients:Enabled, InternalClients:<audience>:BaseAddress (origin only), InternalClients:<audience>:Key. HTTP is rejected unless InternalClients:AllowInsecureHttp is explicitly enabled for a controlled isolated test network. Do not set that flag for untrusted/production networks. The separate deploy/compose.internal-foundation.yaml configures a private test-only DNS network, no host ports, no DB, no bot connection. It is not the final deployment. Existing docker-compose.yaml remains untouched.

Use the actual Identity public token validation and membership lookup when migrating auth (04/06) and gateway routes (27); derive delegated actor from the verified principal, never from arbitrary caller input, then perform destination authorization. Do not forward the public bearer token to another service or accept signed delegation as membership proof. Until that is implemented, there is no public token-to-internal token exchange.

## Contracts for subsequent phases

Internal feature routes versioned under /internal/v1; owned request/response DTOs and stable error codes in the corresponding service Contracts. Gateway must map these to the pinned public HTTP status/error/JSON contract, including existing 202 accepted and command ID. Transport timeout is not proof that a mutation did not run. Future endpoints need explicit caller authorization policies, operation-specific deadlines, bounded request/response size, redacted structured logs. Retry only safe reads with bounded budget or idempotent writes using the same key; current implementation never retries.

### Durable writes and outbox (design gate, no schema added in 02)

- Command owner Playback persists the existing command ID/state/payload/result. Use an idempotency scope of caller + actor + operation + key; compare canonical payload digest, reject reuse with different payload (409), return prior accepted ID/result for equal payload. Store key and command atomically; do not retry an uncertain non-idempotent Lavalink operation. Preserve attempt/claim recovery. Complete implementation and conflict/concurrency tests in 24, before 26 cutover.
- Write owner event and outbox row in the same local transaction; monotonic event/aggregate version and stable event ID. Poll with bounded batches, claim/lease, retries with backoff, mark sent only after acknowledgment; LISTEN/NOTIFY may wake polling, not replace durable delivery. Consumers deduplicate event ID and reconcile sequence gaps via snapshot. At-least-once, no distributed exactly-once claim. No network inside a DB transaction. Define concrete schemas, migration/retention, inbox/consumer tests in owning persistence phases and 24. No placeholder tables or fake outbox worker before owner databases exist.
- Real 401/403 across resource/guild, idempotency conflict, public JWT expiry, HTTP status compatibility and live smoke are mandatory before business activation. Probe tests do not satisfy these remaining gates.

## Verification and rollback

CI adds InternalHttp integration tests and isolated Compose config validation; five existing skeleton smoke jobs remain off by default. Local .NET/Docker not available to author; CI pending. No legacy C# change, public route, production Compose change, schema migration or MobileApp diff. Rollback by reverting the PR. Phase 03 requires accepted foundation; manual baseline evidence remains pending unless recorded by maintainer. Security review required before enabling business endpoints or deploying credentials.
