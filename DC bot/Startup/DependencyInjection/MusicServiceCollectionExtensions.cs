using DC_bot.Configuration;
using DC_bot.Interface.Core;
using DC_bot.Interface.Service.Music;
using DC_bot.Interface.Service.Music.Discovery;
using DC_bot.Interface.Service.Music.Events;
using DC_bot.Interface.Service.Music.Lavalink;
using DC_bot.Interface.Service.Music.Lifecycle;
using DC_bot.Interface.Service.Music.Playback;
using DC_bot.Interface.Service.Music.PlaylistServiceInterface;
using DC_bot.Interface.Service.Music.Presentation;
using DC_bot.Interface.Service.Music.Queue;
using DC_bot.Interface.Service.Music.Search;
using DC_bot.Interface.Service.Music.Tracks;
using DC_bot.Service.Music;
using DC_bot.Service.Music.Controls;
using DC_bot.Service.Music.Discovery;
using DC_bot.Service.Music.Events;
using DC_bot.Service.Music.Lavalink;
using DC_bot.Service.Music.Lifecycle.Cleanup;
using DC_bot.Service.Music.Lifecycle.Connections;
using DC_bot.Service.Music.Lifecycle.PersistentVoice;
using DC_bot.Service.Music.Lifecycle.Recovery;
using DC_bot.Service.Music.Lifecycle.Sessions;
using DC_bot.Service.Music.Playback;
using DC_bot.Service.Music.PlaylistService;
using DC_bot.Service.Music.Presentation;
using DC_bot.Service.Music.Queue;
using DC_bot.Service.Music.Tracks;
using MelodiasMario.Playback.Core.AudioEffects;
using MelodiasMario.Playback.Core.AudioEffects.Internal;
using MelodiasMario.Playback.Core.AudioEffects.UseCases;
using MelodiasMario.Playback.Core.Discovery;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Internal;
using MelodiasMario.Playback.Core.Lifecycle.UseCases;
using MelodiasMario.Playback.Core.MusicSettings.UseCases;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.Internal;
using MelodiasMario.Playback.Core.Playback.UseCases;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.UseCases;
using MelodiasMario.Playback.Infrastructure.Lavalink.AudioEffects;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;
using MelodiasMario.Playback.Infrastructure.Lavalink.Playback;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Microsoft.Extensions.DependencyInjection;

namespace DC_bot.Startup.DependencyInjection;

/// <summary>
/// Registers the music runtime dependencies at the composition root.
/// </summary>
public static class MusicServiceCollectionExtensions
{

    /// <summary>
    /// Registers the music services dependencies with the shared service collection.
    /// </summary>
    /// <param name="services">The services supplied for this operation.</param>
    /// <returns>The service collection with these registrations, allowing further composition.</returns>
    public static IServiceCollection AddMusicServices(this IServiceCollection services)
    {
        services.AddOptions<PlaylistOptions>();
        services.AddOptions<PlaybackLifecycleOptions>()
            .Configure(options =>
        {
            options.JoinDeadline = TimeSpan.Parse(Environment.GetEnvironmentVariable("MUSIC_JOIN_DEADLINE") ?? throw new InvalidOperationException("MUSIC_JOIN_DEADLINE is required."), System.Globalization.CultureInfo.InvariantCulture);
            options.LeaveDeadline = TimeSpan.Parse(Environment.GetEnvironmentVariable("MUSIC_LEAVE_DEADLINE") ?? throw new InvalidOperationException("MUSIC_LEAVE_DEADLINE is required."), System.Globalization.CultureInfo.InvariantCulture);
        })
            .Validate(options => options.JoinDeadline > TimeSpan.Zero
            && options.JoinDeadline.TotalMilliseconds <= uint.MaxValue - 1, "Join deadline must be a positive supported timer duration.")
            .Validate(options => options.LeaveDeadline > TimeSpan.Zero
            && options.LeaveDeadline.TotalMilliseconds <= uint.MaxValue - 1, "Leave deadline must be a positive supported timer duration.")
            .ValidateOnStart();
        services.AddHttpClient("GuildSettings", client => client.Timeout = TimeSpan.FromSeconds(10));
        services.AddHttpClient("PlaybackRecovery", client =>
        {
            client.Timeout = Timeout.InfiniteTimeSpan;
        });
        return services.AddSingleton<ISearchPickerHandler, SearchPickerHandler>()
            .AddSingleton<IRecommendationService, RecommendationService>()
            .AddSingleton<IFavoriteService, FavoriteService>()
            .AddSingleton<ILyricsService, LyricsService>()
            .AddSingleton<ITrackSerializer, LavalinkTrackSerializer>()
            .AddSingleton<PlaybackRemoteProbe>()
            .AddSingleton<PlaybackRecoveryService>()
            .AddSingleton<IPlaybackRecoveryProbe>(provider => provider.GetRequiredService<PlaybackRemoteProbe>())
            .AddSingleton<PlaybackCleanupService>()
            .AddSingleton<LavalinkCleanupAdapter>()
            .AddSingleton<GuildPlaybackSessions>()
            .AddSingleton<MusicControlSettingsService>()
            .AddSingleton<ICurrentTrackService, CurrentTrackService>()
            .AddSingleton<ITrackNotificationService, TrackNotificationService>()
            .AddSingleton<ITrackFormatterService>(provider => new TrackFormatterService(
                provider.GetRequiredService<ICurrentTrackService>().GetCurrentTrackAsync,
                provider.GetRequiredService<IMusicQueueService>().ViewQueue))
            .AddSingleton<PlayerConnectionRetryPolicy>()
            .AddSingleton<PlayerConnectionService>()
            .AddSingleton<IPlayerConnectionService>(provider => provider.GetRequiredService<PlayerConnectionService>())
            .AddSingleton<IPlaybackSessionValidator>(provider => provider.GetRequiredService<PlayerConnectionService>().Connection)
            .AddSingleton<IPlaybackControlSessions>(provider => provider.GetRequiredService<GuildPlaybackSessions>().Store)
            .AddSingleton<IPlaybackControlTransport>(provider =>
                new LavalinkControlTransport(provider.GetRequiredService<GuildPlaybackSessions>().Players))
            .AddSingleton<IPlaybackControlPersistence, PlaybackControlPersistence>()
            .AddSingleton<SessionBoundPlaybackExecutor>()
            .AddSingleton<PlaybackPositionController>()
            .AddSingleton<SeekPlaybackUseCase>()
            .AddSingleton<ForwardPlaybackUseCase>()
            .AddSingleton<RewindPlaybackUseCase>()
            .AddSingleton<RestartPlaybackUseCase>()
            .AddSingleton<GetCurrentTrackUseCase>()
            .AddSingleton<GetVolumeUseCase>()
            .AddSingleton<SetVolumeUseCase>()
            .AddSingleton<PausePlaybackUseCase>()
            .AddSingleton<ResumePlaybackUseCase>()
            .AddSingleton<PlaybackControlPresenter>()
            .AddSingleton<ILavalinkNodeConnectionService, LavalinkNodeConnectionService>()
            .AddSingleton<IPlaybackEventHandlerService, PlaybackEventHandlerService>()
            .AddSingleton<IPlaybackControlService, PlaybackControlService>()
            .AddSingleton(provider => provider.GetRequiredService<GuildPlaybackSessions>().Store)
            .AddSingleton<IAudioEffectCodec, LavalinkFilterMapper>()
            .AddSingleton<IAudioEffectsTransport>(provider =>
            {
                var validation = provider.GetRequiredService<IValidationService>();
                return new LavalinkAudioEffectsAdapter(provider.GetRequiredService<GuildPlaybackSessions>().Players,
                    async (player, token) => (await validation.ValidateConnectionAsync(player, token)).IsValid);
            })
            .AddSingleton<AudioEffectsWorkflow>()
            .AddSingleton<ApplyAudioEffectsUseCase>()
            .AddSingleton<FiltersUseCase>()
            .AddSingleton<GetAudioEffectsUseCase>()
            .AddSingleton<RestoreAudioEffectsUseCase>()
            .AddSingleton<SaveAudioEffectPresetUseCase>()
            .AddSingleton<SetBassBoostUseCase>()
            .AddSingleton<SetKaraokeUseCase>()
            .AddSingleton<SetPitchUseCase>()
            .AddSingleton<SetSpeedUseCase>()
            .AddSingleton<PlaybackFilterPresenter>()
            .AddSingleton<IPlaybackFilterService, PlaybackFilterService>()
            .AddSingleton<IPlaybackStartSessions>(provider => provider.GetRequiredService<GuildPlaybackSessions>().Store)
            .AddSingleton<ITrackStartRecovery>(provider => provider.GetRequiredService<PlaybackRecoveryService>())
            .AddSingleton<ITrackStartTransport>(provider => new LavalinkTrackStartTransport(
                provider.GetRequiredService<GuildPlaybackSessions>().Players, provider.GetRequiredService<PlaybackRemoteProbe>()))
            .AddSingleton<TrackStarter>()
            .AddSingleton<PlaybackQueueWriter>()
            .AddSingleton<PickerSelections>()
            .AddSingleton<PlaybackRequestHandler>()
            .AddSingleton<PlayTrackUseCase>()
            .AddSingleton<PlayNextTrackUseCase>()
            .AddSingleton<IPlaybackRequestService, PlaybackRequestService>()
            .AddSingleton<ITrackPlaybackService, TrackPlaybackService>()
            .AddSingleton<PlaybackContinuationContextFactory>()
            .AddSingleton<PlaybackContinuation>()
            .AddSingleton<HandleTrackEndedUseCase>()
            .AddSingleton<PreviousTrackUseCase>()
            .AddSingleton<UpdateGuildSettingsUseCase>()
            .AddSingleton<ConfigureMusicUseCase>()
            .AddSingleton<SetAutoplayUseCase>()
            .AddSingleton<GetMusicStatusUseCase>()
            .AddSingleton<SkipVoting>()
            .AddSingleton<SkipTrackUseCase>()
            .AddSingleton<SkipToQueueItemUseCase>()
            .AddSingleton<ILavaLinkService, LavaLinkService>()
            .AddSingleton<IQueueTrackReader<ILavaLinkTrack>, QueueTrackReader>()
            .AddSingleton<GetQueueUseCase<ILavaLinkTrack>>()
            .AddSingleton<GetQueueHistoryUseCase>()
            .AddSingleton<FindQueueTrackUseCase<ILavaLinkTrack>>()
            .AddSingleton<AddToQueueUseCase>()
            .AddSingleton<ClearQueueUseCase>()
            .AddSingleton<MoveQueueItemUseCase>()
            .AddSingleton<RemoveQueueItemUseCase>()
            .AddSingleton<ShuffleQueueUseCase<ILavaLinkTrack>>()
            .AddSingleton<IMusicQueueService, MusicQueueService>()
            .AddSingleton<ILifecycleSessions>(provider => provider.GetRequiredService<GuildPlaybackSessions>().Store)
            .AddSingleton<IVoiceLifecycleTransport, VoiceLifecycleTransport>()
            .AddSingleton<JoinVoiceChannelUseCase>()
            .AddSingleton<RecoverPlaybackUseCase>()
            .AddSingleton<CleanupDisconnectedPlayerUseCase>()
            .AddSingleton<TwentyFourSevenService>()
            .AddSingleton<SetPersistentVoiceUseCase>()
            .AddSingleton<EmptyChannelCountdown>()
            .AddSingleton<PersistentVoiceGate>()
            .AddSingleton<LeaveVoiceChannelUseCase>()
            .AddSingleton(TimeProvider.System)
            .AddSingleton<RecoverPersistentVoiceUseCase>()
            .AddSingleton<PlaybackRecoveryWorker>()
            .AddSingleton<PersistentVoiceRecoveryService>()
            .AddSingleton<IDiscordVoiceTransport, DiscordVoiceTransport>()
            .AddSingleton<DiscordPlaybackRecoveryService>()
            .AddSingleton<PlaylistTrackLoader>()
            .AddSingleton<PlaylistTrackDisplayMapper>()
            .AddSingleton<PlaylistPlaybackService>()
            .AddSingleton<PlaylistQueryService>()
            .AddSingleton(provider => new PlaylistMutationService(
                provider.GetRequiredService<RenamePlaylistUseCase>(),
                provider.GetRequiredService<DeletePlaylistUseCase>(),
                provider.GetRequiredService<CreatePlaylistUseCase>(),
                provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<PlaylistService>>()))
            .AddSingleton<MelodiasMario.Playlists.Core.Playlists.IPlaylistTrackProvider, LavalinkPlaylistTrackProvider>()
            .AddSingleton<AddPlaylistTrackUseCase>()
            .AddSingleton<ImportPlaylistUseCase>()
            .AddSingleton<PlaylistTrackMutationService>()
            .AddSingleton<IPlaylistService>(provider => new PlaylistService(provider.GetRequiredService<PlaylistQueryService>(), provider.GetRequiredService<PlaylistMutationService>(), provider.GetRequiredService<PlaylistTrackMutationService>()))
            .AddSingleton<ITrackSearchResolverService, TrackSearchResolverService>();
    }
}
