# Playback audio effects, phase 18

The active bot retains its Discord player registry and the phase 15 session store. Text, slash and mobile commands share the same Core workflow. The standalone host remains inactive.

| Boundary | Responsibility |
| --- | --- |
| Bot | Validate the mobile envelope, resolve live Discord permissions and voice identity, localize outcomes and paginate custom presets |
| Playback Core | Parse commands, validate settings and presets, reserve the current session, reconcile reads and verify changes and recovery |
| Playback Infrastructure | Translate immutable filter values, preserve plugin JSON, query node capabilities, stage SDK changes and read the authoritative player |
| Playback Persistence | Read and write guild presets using the current EF context and serializable retry policy |

## State transitions

1. Read the current player under the guild reservation. An independent read resolves an earlier uncertain change. Individual edits retain unrelated settings. Reset and preset selection replace the map. Player output volume remains independent of filter gain.
2. Validate every command in a mobile batch before accessing the player. A trailing custom save writes only a draft. Saving requires guild management rights and the player voice channel. Deletion requires management rights. Overwriting an existing name requires explicit consent.
3. Check node capabilities and stage the full map. Mark the desired change pending and dispatch once. Compare normalized readback including plugin data before publishing it. A timeout or mismatch keeps the prior confirmed snapshot and the pending marker. A subsequent show reconciles the actual state without another commit.
4. Save confirmed effects and refresh source position for a timescale change only while the same attempt and queue item remain ready and the source matches. A storage failure after verification produces a warning. A replacement player must verify the last confirmed state before publication.

## Compatibility and rollback

Version 1 custom presets retain raw equalizer gains. Version 2 uses equalizerUnit=dB and whole gainDb values from -12 through 12. The conversion is (4^(dB/12) - 1) / 3. Plugin-specific presets are rejected. The existing filter_preset table, guild and name key, JSONB column and EF entity name remain unchanged.

AudioEffects and GuildSettings retain independent command types and authorization. GuildSettings continues to handle autoplay, persistent voice, vote skip and DJ settings. This change adds no routes or payload fields.

Run AdvancedFilterTests, FilterPresetRepositoryTests and FilterPresetTransactionTests. Before rollout, check the Discord and mobile surfaces against an isolated Lavalink node, including a reconnect, a paused track and a draft save.

For rollback, drain active changes and reconcile uncertain writes with a fresh read. Revert the facade, DI registrations, API imports and repository move together. Retain one session store and one bot owner. Existing presets require no conversion.
