# lavalink-server

This directory configures the Lavalink node for playback and Discovery.

## Overview

The [default stack](../docker-compose.yaml) mounts [application.yaml](application.yaml) at `/opt/Lavalink/application.yaml`. Follow the [setup guide](../deploy/local/README.md) to create the root environment and start the services.

## Subfolders

The default stack uses the configuration at the root of this directory.

## Node configuration

### application.yaml

**Files:** [application.yaml](application.yaml)

**Purpose:** Playback connects to `lavalink:2333` on the private voice network. The node port is not published. Discovery uses a separate authenticated read-only proxy. Compose passes the generated `MS_NODE_KEY` to the node, Playback and the proxy. The cipher and Discovery proxy use their own keys.

Set optional provider credentials in the root environment using the `MS_` names from the template. Recreate affected containers after changing credentials. Avoid printing the expanded configuration or sharing logs containing secrets.

### Lyrics

**Purpose:** LavaSrc registers YouTube and LRCLIB for LavaLyrics. A lookup through LRCLIB sends the track title and artist to that service. Discovery reads the provider's plain text and any timestamped lines through the existing read-only proxy. Source availability and timing vary by track.

Restart the Lavalink node after applying changes to the mounted configuration. A restart can interrupt active playback.

## Related Components

- [Default stack](../docker-compose.yaml) - Mounts the configuration.
- [Local setup](../deploy/local/README.md) - Configures the node and authenticated proxy.
- [Discovery](../src/Services/Discovery) - Retrieves lyrics for the captured track.
