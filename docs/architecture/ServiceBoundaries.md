# Phase 01 — service foundation

Base: 29cff45edd4be37912acf60ffd6c64910021e83e (merged PR #100). [Baseline CI](https://github.com/GSG9HUN/business/actions/runs/47440063417) concluded successfully. Manual live E2E, sanitized runtime golden contracts and actual database restore evidence are not verified; they remain release blockers. Phase 01 is non-activating scaffolding, requested after the baseline merge.

## Ownership

| Service | Owns | Future database |
| --- | --- | --- |
| Playback | Discord gateway/voice, session, queue, playback, repeat, effects, recovery, music settings, durable commands | playback_db |
| Playlists | playlist and track CRUD, import, artwork, snapshot create | playlist_db |
| Discovery | search, search picker, favorites, lyrics, recommendations | discovery_db |
| Identity | OAuth, users, sessions, guild membership, premium, language preference | identity_db |
| MobileGateway | public REST/SignalR and owner-service clients; no business database | none |

Every service has a Core, Contracts, Infrastructure, Persistence and a Web host (Playback.Host or the other services' Api). The MobileGateway is a separate web application. No business code has been moved. No database or connection is configured in the skeletons. Each host exposes GET /health/live (200) and GET /health/ready (503 until activation). No public feature routes or service calls yet. Do not deploy the skeletons as production services. The existing Compose, Discord bot, API and legacy solution continue running unchanged.

## Dependencies

Core and Contracts have no project, package or explicit framework references initially; a future approved pure-library dependency requires updating the architecture rule. Core defines ports and actual command-specific Use Cases as features migrate. Contracts contain versioned transport DTOs only. Persistence implements its own Core ports; Infrastructure implements its own Core ports and may use published Contracts. Hosts compose own service projects and published Contracts. The gateway may reference published Contracts only. No cross-service Core, Persistence, Infrastructure or Host reference; no other service SQL or EF entity reuse. Runtime boundaries, security and ownership verification are separate gates.

A single shared architecture test project in tests/Architecture validates the declared project graph and the solution membership for all four services and gateway. It avoids four duplicated tests. It checks project XML (not a complete compiled IL or transitive package audit); extend it as the graph evolves. Unit, integration, wire contract and E2E test projects will be created with their first real tests, not empty placeholders. New code remains one command = one Use Case, shared workflow logic once.

## Build and smoke

```bash
dotnet restore MelodiasMario.sln
dotnet build MelodiasMario.sln --configuration Debug --no-restore
dotnet build MelodiasMario.sln --configuration Release --no-restore
dotnet test tests/Architecture/MelodiasMario.ArchitectureTests.csproj --configuration Debug --no-build
dotnet build "DC bot.sln" --configuration Debug
```

The root legacy desktop CI now explicitly builds DC bot.sln; this is necessary because two solutions would make the previously unqualified build ambiguous. The migration workflow still runs legacy checks and additionally builds both configurations of the new solution, executes architecture tests, builds the five Docker images, and tests their health/404 behavior in isolated containers with no credentials. The new solution includes the new projects only; the original legacy solution remains the source of truth for active functionality.

## Acceptance and rollback

CI evidence required: legacy tests, EF pending model check, isolated legacy Compose, new solution builds, architecture tests, all five new image smoke checks. No mobile diff, no schema changes, no runtime activation. Manual phase 00 evidence remains outstanding unless recorded by the maintainer; obtain before behavior-changing migration or cutover. Phase 02 depends on accepted phase 01. Revert this PR to remove the skeletons and restore prior CI definitions. No DB changes or new active service to undo.
