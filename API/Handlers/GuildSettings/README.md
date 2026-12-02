# GuildSettings

Settings reads and durable mutation acceptance after membership, premium and fresh Discord access checks.

## Overview

Uses the existing API authentication, guild validation and command persistence boundaries.

## Components

### GuildSettingsHandlers

**Files:** `GuildSettingsHandlers.cs`

**Purpose:** Settings reads and durable mutation acceptance after membership, premium and fresh Discord access checks.

**Validation Checks:**

- Build API/API.csproj from the repository root.
- Live requests require DISCORD_TOKEN and the bot's guild membership.

## Related Components

- [API](../../README.md) - API ownership and deployment.
