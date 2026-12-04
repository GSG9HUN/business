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

This cleanup covers C# files introduced by phases 00–02. Phase 00 had no C# source changes. The existing enum InternalCallStatus already follows these conventions. No runtime, data or API behavior is intended to change.
