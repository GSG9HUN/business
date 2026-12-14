# Playback lifecycle and guild music settings, phase 23

The active bot hosts Discord and Lavalink adapters and the only recovery worker. The API mounts the shared MobileGateway route. No additional host, writer, message consumer or database migration is required. Existing command names and MobileApp remain unchanged.

## Session ownership

- The captured guild, generation and player handle identify the session. PlayerConnection validates readiness, observes late joins and retains ownership of cleanup after caller cancellation. JoinVoiceChannelUseCase subscribes to track completion before starting a waiting occurrence through TrackStarter.
- Explicit leave disables persistent voice before cleanup and clears remembered recovery intent, filters and volume. A failed disconnect leaves the batch open. A missing local player cannot release an uncertain start without remote node evidence.
- Persistent mode uses saved channels even when the queue is empty. Disabling preserves both preferred IDs. With persistent mode off, a reconnect requires process-local channel intent and recoverable music. A gateway reconnect can refresh only its captured generation inside the recovery window.
- A single PlaybackRecoveryWorker starts both the 30-second pending scan and five-second maintenance pass. Duplicate starts are rejected. Voice and voting share one maintenance pass per guild. An automatic leave requires five continuous minutes without human listeners in the same generation. It rechecks listeners and persistent mode under the preference gate.

## Settings and permissions

GET and POST /api/guilds/{guildId}/music-settings retain authentication, guild validation, rate limiting, the existing response fields and string role IDs. POST queues guild_settings and returns HTTP 202. The bot accepts exactly one absolute persistent, autoplay, voteSkip or djRole change. A null role clears the preference.

The API checks membership and premium before live Discord access. The bot rechecks live management rights, role existence and premium at execution. Discord music-config writes use the same checks. Reading music-config stays available without premium. Discord autoplay changes require the current voice channel. Enabling persistent mode requires a matching joined voice channel. Mobile updates prefer the saved response channel when it is still usable.

With `IdentityOwner:Enabled` set, the bot registers Playback Infrastructure’s `IdentityPremiumClient` for the delegated GET /internal/v1/identity/playback/{guildId}/premium. Only the legacy mode registers the local `GuildPremiumAccess` adapter. Remote mode uses the existing playback-to-identity credential. An unavailable or malformed response denies a privileged write. There is no cached grant or local fallback in remote mode.

Playback.Persistence owns guild_music_settings, guild_music_control_settings and the voice preferences on guild_data. Existing EF namespaces and columns are preserved. GuildDataRepository remains a compatibility facade for older callers.

## Verification and rollout

Run AudioLeaveLifecycleTests, MusicControlSettingsTests, PlaybackCommandRoutingTests, GatewayGuildAccessTests, GatewayGuildSettingsTests, GuildPremiumRegistrationTests, ConfigureMusicUseCaseTests, GuildMusicControlSettingsRepositoryTests and GuildDataRepositoryTests. Check pending EF model changes. In staging verify a delayed join, a dropped gateway, 24/7 restoration, empty-room leave, explicit leave, an expired subscription and a removed role between enqueue and execution.

Deploy Identity first when using the remote owner. Stop the previous bot before starting the new one. For rollback freeze command admission and recovery, drain active operations and reconcile pending attempts with node evidence. Restore the previous bot and API with a single recovery owner. Keep unresolved guilds fenced and never replay uncertain transport operations. Retire the additive Identity route only after all callers have rolled back.
