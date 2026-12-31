# Live Discord, Lavalink and mobile checks

Use this checklist for a manual run in a dedicated test guild. An unchecked item means the behavior has not been verified in this run. The [automated stack test](../../tests/LocalStack/verify.sh) uses simulated Discord and audio providers, so a green CI run does not cover these steps.

## Nightly automation

[Live E2E](../../.github/workflows/dotnet-e2e.yml) runs at 02:00 UTC every night on the default branch (`main`). A maintainer can also dispatch it on `main`. Pull requests and normal builds cannot start it.

Configure the repository secrets `E2E_DISCORD_TOKEN` and `DISCORD_TEST_GUILD_ID`. Use a separate bot installed only in the test guild, enable Server Members Intent and Message Content Intent, and keep every other instance of that bot offline. The job fails on missing secrets, an unexpected guild or a failed check. It never uses the production bot token.

The [runner](../../tests/Live/verify.sh) starts the default Compose stack with fresh credentials. It registers a temporary mobile account for the test guild owner and waits for Discord membership to reach Identity through Playback. It checks the real Lavalink node, gateway authentication, queue, favorites and a playlist write/read round trip. Only disposable data is modified. The job uploads a status report without credentials and tears down its Compose project.

The runner signs a short-lived test identity locally. OAuth login, audible playback, Discord chat commands and physical device behavior still require the manual checks below.

## Prepare a test session

- [ ] Follow the [local setup guide](../../deploy/local/README.md) with a dedicated Discord application, a test guild and one bot process. Confirm that the bot can read and reply in the test text channel and connect and speak in the voice channel.
- [ ] Use an account with guild access and an active premium entitlement for the mobile controls. Have a second test user available for the access check. Select two playable test tracks and a unique temporary playlist name.
- [ ] Confirm the app's API and SignalR addresses reach the same gateway. The default binding is host loopback. On a USB-connected Android test device, `adb reverse tcp:5281 tcp:5281` can forward the default port to the development machine. Match the OAuth callback to the registered URI and the app's deep link. Keep PostgreSQL, Lavalink and internal services private.
- [ ] Check `docker compose ps` and `curl -fsS http://127.0.0.1:5281/health/ready` on the host. Adjust the port if configured. Confirm that Playback connects to Discord and Lavalink in `docker compose logs --tail 100 playback lavalink`.

## Run in order

| Check | Action | Expected result |
| --- | --- | --- |
| 1. Login | Complete Discord OAuth on the device and select the test guild. | The callback opens the app, the authorized guild appears and its player and queue load. |
| 2. Discord entry points | Send `!ping` with the configured prefix and run `/ping`. Open the help menu. | Each invocation receives one response. Help navigation works without a second bot replying. |
| 3. Voice and search | Join voice, start the first track with `/play`, then search for and enqueue the second track from the app. | Audio is audible. Discord and the app agree on the current track and the next item. |
| 4. Mobile command | Pause from the app. Inspect the accepted command and its status as described below. Resume from Discord. | Audio pauses and resumes. The player updates on the device without a manual refresh. |
| 5. Queue | Skip to the second track with sufficient permissions or votes. | The queue advances once. The second track becomes current and audio continues. |
| 6. Effects | Record the original volume and EQ. Apply a small EQ change, save a test preset, reopen the editor and restore the original settings. | The confirmed controls survive reopening. The saved preset can be selected and removed. |
| 7. Catalog | Create a test playlist, add a track and reopen it. Add a favorite in the app and reopen favorites. | Track order persists and the favorite belongs to the test account. |
| 8. Access | With a different authorized guild member, request the first user's command status. | `GET /api/commands/{commandId}` returns 403 for the other member. Their client does not receive the first user's private command result. |
| 9. Reconnect | Disconnect the device, change playback from Discord, reconnect and reselect the guild. | The app loads current player, queue and bot status. A subsequent change appears once. |
| 10. Restart | In the isolated stack, stop playback, restart the Playback service and wait for readiness. Reopen the playlist and play a track again. | The playlist remains available, one bot responds and a new command succeeds. |

## If a command stalls

1. Record the UTC time, service versions and returned command ID. For `POST /api/guilds/{guildId}/playback/pause`, follow the `202` response's `Location` with the same signed-in user. Check the terminal `done` or `failed` state before retrying.
2. If the command remains pending, inspect Playback worker logs and database readiness. If it failed, inspect the reported error and the [Playback log events](../architecture/PlaybackEvents.md) surrounding the operation.
3. If the command completed but the UI is stale, check the connection to `/hubs/mobile` and the result of `JoinGuildAsync`. Compare the current `GET /api/guilds/{guildId}/player` and `GET /api/guilds/{guildId}/queue` responses with the UI. See the [event delivery path](../architecture/Microservices.md#command-wake-up-and-client-updates).

## Finish and record

- [ ] Remove only the test playlist, favorite and preset created for this run. Restore the initial player settings, disconnect the bot from voice and sign out. If you created the Android port forwarding rule, remove it with `adb reverse --remove tcp:5281`.
- [ ] Stop the dedicated stack with `docker compose down` when finished. Keep the volumes and their credentials together.
- [ ] Record the commit, mobile build, device, UTC time, check number, result (pass, fail or blocked), expected and observed behavior, and relevant command ID. Redact personal identifiers and secrets. Never attach an OAuth code, bearer token, SignalR query string, raw environment file or unredacted logs.
