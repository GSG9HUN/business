# GuildSettings

Fresh Discord role and management access for authenticated server preferences.

## Overview

Uses the existing API authentication, guild validation and command persistence boundaries.

## Subfolders

### Models/

**Files:** `GuildSettingsAccess.cs` and `GuildSettingsRole.cs`.

**Purpose:** Fresh guild access and selectable role records.

---

## Components

### DiscordGuildSettingsClient

**Files:** `DiscordGuildSettingsClient.cs`

**Purpose:** Fresh Discord role and management access for authenticated server preferences.

**Validation Checks:**

- Build API/API.csproj from the repository root.
- Live requests require DISCORD_TOKEN and the bot's guild membership.

## Related Components

- [API](../../README.md) - API ownership and deployment.
