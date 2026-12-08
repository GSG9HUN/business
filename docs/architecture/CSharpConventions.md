# C# conventions for the microservice migration

Applies to all new C# sources in src/ and tests/. Preserve the existing legacy code outside the current feature PR and never reformat MobileApp.

## Source layout

- Four spaces, no tabs; Allman braces. Always use braces for if/else, loops and other embedded control-flow statements, including a single statement.
- File-scoped namespaces; one principal named type per file, filename matches type. Keep simple immutable records and enums concise.
- System usings first, other namespaces ordered alphabetically. No unused usings.
- PascalCase for types, methods, properties and constants; camelCase for parameters and locals; _camelCase for private instance fields. Async methods end in Async (except framework-required names).
- Explicit constructors and private readonly dependencies for stateful types when they make lifetime and ownership clearer. Use primary constructors only for straightforward classes where they improve readability.
- Prefer readable guard clauses, named intermediate values and small meaningful methods to chained nested expressions. Use var when the type is evident. Do not invent a wrapper, validator, helper class or interface merely to reduce a line count.
- Put each command's Use Case in its own file. Share genuine business logic without copying it. Keep Core independent of transport, persistence and host SDKs.
- XML documentation for public contracts and non-obvious guarantees; comments explain intent or invariants, not every line. Preserve cancellation, status codes, security boundaries and transaction behavior in refactoring.

## Descriptive dependency and parameter names

- Name injected dependencies after their responsibility or interface, without the leading interface I. For example, `IGuildAccessRepository guildAccessRepository` is assigned to `_guildAccessRepository`, not `repository` or `_repository`.
- Name use-case dependencies and local instances after the actual operation, including the `UseCase` suffix: `GetGuildsUseCase getGuildsUseCase`, `SetGuildLanguageUseCase _setGuildLanguageUseCase`. Do not use bare `useCase` or `_useCase`.
- Apply the same rule to services, clients, stores, factories, handlers, validators, options, callbacks, parameters and locals wherever a specific name improves clarity. Prefer `localizationService`, `profileSettingsRepository` and `resolveGuildDataRepository` over generic `service`, `repository` or `resolve`. If multiple dependencies have the same type, distinguish their roles (e.g. `sourcePlaylistRepository`, `destinationPlaylistRepository`).
- Keep constructor parameters and private fields aligned: camelCase parameter, matching _camelCase field. Do not rename external wire properties or break existing named-argument callers merely for style.
- Apply this convention in production code and tests, including mocks and use-case instances. Ordinary short locals such as `user`, `guildId`, `settings` or `result` remain fine when their meaning is obvious. Do not mechanically lengthen every identifier.
- Review descriptive naming on every refactoring PR. The formatter verifies syntax/layout, not semantic naming quality.

Example:

```csharp
private readonly IGuildAccessRepository _guildAccessRepository;

public GetGuildsUseCase(IGuildAccessRepository guildAccessRepository)
{
    _guildAccessRepository = guildAccessRepository;
}
```

A handler receiving this dependency should use `GetGuildsUseCase getGuildsUseCase` and call `getGuildsUseCase.ExecuteAsync(...)`.

## Tests

- Arrange / act / assert with blank lines and clear variable names; descriptive method names stating scenario and outcome.
- One behavior per test when practical; parameterized inputs for the same behavior. Keep unrelated auth/error paths separate.
- Keep reusable fixtures and test doubles in their own named files. Do not replace assertions with weaker tests.

## Review and enforcement

Run from the root after restore:

```bash
dotnet format whitespace MelodiasMario.sln --no-restore --verify-no-changes
dotnet format style MelodiasMario.sln --no-restore --verify-no-changes --diagnostics IDE0011 --severity warn
dotnet build MelodiasMario.sln --configuration Debug --no-restore
```

The migration CI enforces whitespace and required braces on the new solution. Naming, feature ownership, complexity and appropriate documentation still require review; the formatter cannot guarantee readable design. If formatting fails, run the formatter without --verify-no-changes, inspect the diff, and rerun tests. Do not apply a solution-wide formatter to the legacy solution or change behavior simply to satisfy a style rule.

These conventions apply to every remaining migration phase. Keep naming-only changes free of runtime, data or API behavior changes.

## Use case entry points

Each use case owns one operation and exposes exactly one public method, `ExecuteAsync`, with a cancellation token. Keep implementation steps private. Extract a shared component when multiple operations need the same rule.

When callers identify the same resource differently, model the alternatives in one request. For example, Playlists accepts a guild and name from Discord or an already authorized target from the API. Resolve the name once and preserve the durable ID through the write. Keep authorization at the host boundary.

Give independent queries their own use cases. Repositories can expose multiple descriptive storage methods such as `GetByIdAsync` and `RenameAsync`. Framework calls inside them keep their SDK names.

Apply this convention to new and migrated operations. The Playlists unit suite checks the public surface of every Playlists Core use case.
