# Discord commands and presentation, phase 25

The running bot keeps the only Discord connection and command worker. Playback.Host now owns the Discord sources and registration extensions under `Discord` and `Hosting`. The current bot compiles those same files as links. Keep its Discord event subscriptions and runtime dependencies in place until the phase 26 cutover. Starting Playback.Host alone still exposes only its existing endpoints.

## Command flow

- Text and slash inputs resolve through one case-insensitive command registry. Aliases refer to the canonical entry and cannot duplicate another name. Help shows one entry per command. The catalog contains 50 commands in seven categories. Grouped commands share slash modules.
- Help, Ping and Tag each have one Discord-specific use case. The slash executor provides the message adapter, handles deferral and supplies an acknowledgement only when needed. A failed message lookup after acknowledgement must never trigger a second reply.
- Feature presenters own titles and page content. Shared services build embeds, localize messages and manage caller-bound pagination. Identity remains the source for guild languages when owner mode is enabled.
- The active music and playlist adapters still call ILavaLinkService and PlaylistService. Keep these until their callers have migrated. The reaction handler depends on the smaller IReactionPlayback interface.

## Verification and rollout

Publish both projects from the repository root. Check the English and Hungarian dictionaries under `localization` and the JSON defaults under `guildFiles` against the sources in `DC bot`. Preserve the existing working directory and guild data volume on upgrade. Deploy only the updated bot for Discord traffic. Roll back by restoring the previous bot build and its matching resources. This change requires no data migration.

CommandHelpTests checks the catalog and both languages. EmbedResponseTests covers deferred responses and fallback. ReactionHandlerEndToEndTests uses a playback test double. Before moving the connection, exercise text and slash commands, controls and paging in a test guild with a real Lavalink node.

The existing repeat reaction only acknowledges the emoji. Before wiring a state change, scope events to the active control message, validate the reacting member and test duplicate events and conflicts with list repeat. Use the repeat command for actual changes in the meantime.
