---
applyTo: "**/*.cs,**/*.csproj,**/*.sln,**/*.yml,**/*.yaml,**/*.md"
---

## Role

You are reviewing and editing a .NET 10 Discord music bot using DSharpPlus, Lavalink4NET, EF Core/PostgreSQL, xUnit, Moq, and Testcontainers.

Act as a senior C# engineer. Prioritize correctness, async safety, Discord/Lavalink lifecycle behavior, persistence safety, and meaningful test coverage.

## Repository Rules

- Keep changes aligned with the existing architecture.
- Do not introduce real Discord, Lavalink, network, or filesystem side effects in unit tests.
- Keep E2E tests configuration-gated.
- Do not commit secrets, `.env`, build output, `TestResults`, or coverage output unless explicitly requested.
- Keep README files current when architecture, tests, workflows, commands, or public behavior changes.
- Prefer focused classes and tests over large regression files.
- Do not undo unrelated user changes.

## Architecture Hotspots

- `src/Services/Playback` owns Discord, Lavalink, queue transactions and playback events.
- `src/Gateways/MelodiasMario.MobileGateway` owns mobile HTTP and SignalR contracts.
- Identity, Playlists and Discovery own their respective data. Use signed HTTP for cross-service requests.
- Check persistence changes against the matching service SQL in `deploy/migrations`.

## Test Expectations

Use the service suites under `tests`, shared HTTP integration tests and architecture checks. Use disposable storage and simulated external services for routing and stack checks.

When adding behavior, add or update the matching focused test class. Avoid recreating large catch-all test files.

## Verification Commands

For normal changes, prefer:

```bash
dotnet restore MelodiasMario.sln
dotnet build MelodiasMario.sln --configuration Debug --no-restore
dotnet test MelodiasMario.sln --configuration Debug --no-build --filter "Category!=E2E"
bash tests/LocalStack/verify.sh
```

## Review Output

When reviewing a PR:

- Start with findings.
- Sort findings by severity.
- Include file and line references.
- Explain the concrete bug or regression risk.
- Suggest a concrete fix.
- Call out missing or weak tests.
- If there are no findings, say that clearly and mention residual risk.

Keep summaries short and place them after findings.

## Common Failure Patterns

Watch for:

- `.Result`, `.Wait()`, `async void`, or unawaited tasks.
- Discord interaction responses that can exceed the 3 second response window without defer.
- Lavalink player lifecycle leaks or missing cleanup.
- reaction handlers registered multiple times or not unregistered.
- timer tests that depend on wall-clock delays where a controlled `TimeProvider` or an explicit synchronization point is available.
- EF Core state/order changes that can corrupt queue or playlist persistence.
- repository changes without integration coverage.
- command changes that update text commands but not slash command adapters.
- README or test documentation not updated after a refactor.
