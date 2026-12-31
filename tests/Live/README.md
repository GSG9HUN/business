# Live

Verifies Discord membership, Lavalink and the mobile gateway against a disposable deployment.

## Overview

- [discord.py](discord.py) validates that the test bot belongs to exactly one expected guild.
- [verify.sh](verify.sh) provisions the stack, verifies the synchronized membership and runs the gateway checks.
- [Live E2E](../../.github/workflows/dotnet-e2e.yml) schedules and serializes the runs on main.

## Related Components

- [Live checks](../../docs/testing/LiveE2E.md) lists the required credentials and remaining device checks.
- [Gateway checks](../LocalStack/check.py) use a short-lived identity in the disposable stack.
