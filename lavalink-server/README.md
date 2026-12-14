# Lavalink

The [default stack](../docker-compose.yaml) mounts [application.yaml](application.yaml) at `/opt/Lavalink/application.yaml`. Follow the [setup guide](../deploy/local/README.md) to create the root environment and start the services.

Playback connects to `lavalink:2333` on the private voice network. The node port is not published. Discovery uses a separate authenticated read-only proxy. Compose passes the generated `MS_NODE_KEY` to the node, Playback and the proxy. The cipher and Discovery proxy use their own keys.

Set optional provider credentials in the root environment using the `MS_` names from the template. Recreate affected containers after changing credentials. Avoid printing the expanded configuration or sharing logs containing secrets.
