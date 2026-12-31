# ci

[CI](../../.github/workflows/ci.yml) selects checks for pull requests and pushes to staging-trunk and refactor/microservices. The [main workflow](../../.github/workflows/production.yml) calls the same checks before an optional deployment.

## Overview

| Changed files | Checks |
| --- | --- |
| MobileApp source and build files, Android action or mobile workflow | Android debug build |
| Mobile realtime contracts, translations or notification mapping | Android build and .NET architecture tests |
| Service code, tests, Docker, deployment and other backend inputs | Windows and Linux builds, EF models, architecture, integration, images and production rehearsal |
| Both platforms or shared path selection rules | Both sets |
| Markdown, docs and GitHub instructions only | Routing and required status |

[changes.py](changes.py) compares the PR head to its merge base. Pushes compare the previous tip and the new revision. Deleted and renamed paths count. Manual release checks and unavailable push baselines select both sets. Use the stable `Required checks` status in branch protection so intentionally skipped jobs do not block a PR.

## Subfolders

### SchemaCheck/

**Files:** [Program.cs](SchemaCheck/Program.cs), [ModelOptions.cs](SchemaCheck/ModelOptions.cs), [factories and snapshots](SchemaCheck/).

**Purpose:** Check EF Core models without starting the services. The snapshots cover Identity, Playlists and both Playback contexts. Discovery uses Npgsql directly. The [stack check](../../tests/LocalStack/verify.sh) exercises SQL provisioning and restore for all four databases.

## Operations

### Model changes

**Usage:** Run from the repository root with .NET 10.

```sh
dotnet run --project tools/ci/SchemaCheck
```

**Validation Checks:** Each context runs `Database.HasPendingModelChanges()` against its own snapshot. A mismatch fails CI. This checks model drift against the reviewed baseline. It cannot prove that a SQL script implements the change. Review the matching [service SQL](../../deploy/migrations/) and run the stack checks before accepting a new snapshot.

After preparing a schema change, regenerate the affected snapshot with EF tooling. The example uses Identity and dotnet-ef 10.0.16.

```sh
dotnet ef migrations add ReviewIdentity --project tools/ci/SchemaCheck --context IdentityDbContext --output-dir obj/review/IdentityDbContext --namespace SchemaCheck.Snapshots
dotnet run --project tools/ci/SchemaCheck
```

Keep the updated model snapshot in `SchemaCheck/Snapshots/`. The temporary EF migration under `obj/` is excluded from compilation and version control. The services continue to apply their own SQL histories. Never run `database update` against a service from this project.

### First promotion

**Purpose:** Bootstrap the .NET 10 workflow while the default branch still tries to build the retired solution. After the reviewed changes reach `staging-trunk` and CI passes, run the existing nightly workflow once from that branch before the next scheduled merge.

```sh
gh workflow run nightly-staging-trunk-merge.yml --ref staging-trunk
```

The staging run requires the latest staging commit and a legacy main. It verifies the merged tree, pushes main on success and skips automatic production delivery. Subsequent runs use main at 00:17 Budapest time. A staging dispatch is rejected after the transition.

## Related Components

- [Live E2E](../../docs/testing/LiveE2E.md) covers the test bot configuration and the nightly run.
- [Production](../../deploy/production/README.md) describes the separate deployment switch and credentials.
