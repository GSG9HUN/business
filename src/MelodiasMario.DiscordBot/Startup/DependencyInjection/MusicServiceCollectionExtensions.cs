using MelodiasMario.Application.Discovery.Ports;
using MelodiasMario.Application.Playlists.Configuration;
using MelodiasMario.Application.Playlists.Ports;
using MelodiasMario.Configuration;
using MelodiasMario.Infrastructure.Lavalink.Discovery;
using MelodiasMario.Interface.Service.Music;
using MelodiasMario.Interface.Service.Music.Discovery;
using MelodiasMario.Interface.Service.Music.Events;
using MelodiasMario.Interface.Service.Music.Lavalink;
using MelodiasMario.Interface.Service.Music.Lifecycle;
using MelodiasMario.Interface.Service.Music.Playback;
using MelodiasMario.Interface.Service.Music.PlaylistServiceInterface;
using MelodiasMario.Interface.Service.Music.Presentation;
using MelodiasMario.Interface.Service.Music.Queue;
using MelodiasMario.Interface.Service.Music.Repeat;
using MelodiasMario.Interface.Service.Music.Search;
using MelodiasMario.Interface.Service.Music.Tracks;
using MelodiasMario.Service.Music;
using MelodiasMario.Service.Music.Controls;
using MelodiasMario.Service.Music.Discovery;
using MelodiasMario.Service.Music.Events;
using MelodiasMario.Service.Music.Lavalink;
using MelodiasMario.Service.Music.Lifecycle.Cleanup;
using MelodiasMario.Service.Music.Lifecycle.Connections;
using MelodiasMario.Service.Music.Lifecycle.PersistentVoice;
using MelodiasMario.Service.Music.Lifecycle.Recovery;
using MelodiasMario.Service.Music.Lifecycle.Sessions;
using MelodiasMario.Service.Music.Playback;
using MelodiasMario.Service.Music.PlaylistService;
using MelodiasMario.Service.Music.Presentation;
using MelodiasMario.Service.Music.Queue;
using MelodiasMario.Service.Music.Repeat;
using MelodiasMario.Service.Music.Tracks;
using Microsoft.Extensions.DependencyInjection;

namespace MelodiasMario.Startup.DependencyInjection;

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
        services.AddHttpClient("PlaybackRecovery", client =>
        {
            client.Timeout = Timeout.InfiniteTimeSpan;
        });
        services.AddSingleton<IDiscoveryTrackCodec, LavalinkDiscoveryTrackCodec>();
        services.AddSingleton<MelodiasMario.Application.Discovery.Favorites.FavoriteService>();
        services.AddSingleton<MelodiasMario.Application.Discovery.Lyrics.LyricsService>();
        services.AddSingleton<MelodiasMario.Application.Discovery.Recommendations.RecommendationService>();
        services.AddSingleton<ILyricsProvider, LavalinkLyricsProvider>();
        services.AddSingleton<IRecommendationProvider, LavalinkRecommendationProvider>();
        services.AddSingleton<LavalinkDiscoverySourceProvider>();

        return services.AddSingleton<ISearchPickerHandler, SearchPickerHandler>()
            .AddSingleton<IRecommendationService, RecommendationService>()
            .AddSingleton<IFavoriteService, FavoriteService>()
            .AddSingleton<ILyricsService, LyricsService>()
            .AddSingleton<ITrackSerializer, LavalinkTrackSerializer>()
            .AddSingleton<PlaybackRemoteProbe>()
            .AddSingleton<PlaybackRecoveryService>()
            .AddSingleton<PlaybackCleanupService>()
            .AddSingleton<GuildPlaybackSessions>()
            .AddSingleton<MusicControlSettingsService>()
            .AddSingleton<IRepeatService, RepeatService>()
            .AddSingleton<ICurrentTrackService, CurrentTrackService>()
            .AddSingleton<ITrackNotificationService, TrackNotificationService>()
            .AddSingleton<ITrackFormatterService, TrackFormatterService>()
            .AddSingleton<PlayerConnectionRetryPolicy>()
            .AddSingleton<IPlayerConnectionService, PlayerConnectionService>()
            .AddSingleton<ILavalinkNodeConnectionService, LavalinkNodeConnectionService>()
            .AddSingleton<IPlaybackEventHandlerService, PlaybackEventHandlerService>()
            .AddSingleton<IPlaybackControlService, PlaybackControlService>()
            .AddSingleton<IPlaybackFilterService, PlaybackFilterService>()
            .AddSingleton<IPlaybackRequestService, PlaybackRequestService>()
            .AddSingleton<ITrackPlaybackService, TrackPlaybackService>()
            .AddSingleton<ITrackEndedHandlerService, TrackEndedHandlerService>()
            .AddSingleton<ILavaLinkService, LavaLinkService>()
            .AddSingleton<IMusicQueueService, MusicQueueService>()
            .AddSingleton<DisconnectedPlayerCleanupService>()
            .AddSingleton<TwentyFourSevenService>()
            .AddSingleton<PersistentVoiceGate>()
            .AddSingleton<PersistentVoiceLeaveService>()
            .AddSingleton<PersistentVoiceRecoveryService>()
            .AddSingleton<DiscordPlaybackRecoveryService>()
            .AddSingleton(provider => new PlaylistTrackLoader(
                provider.GetRequiredService<Lavalink4NET.IAudioService>(),
                provider.GetRequiredService<ITrackSearchResolverService>().ResolveSearchMode,
                provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<PlaylistService>>()
            ))
            .AddSingleton<IPlaylistTrackProvider>(provider => provider.GetRequiredService<PlaylistTrackLoader>())
            .AddSingleton(provider => new PlaylistTrackDisplayMapper(
                provider.GetRequiredService<IPlaylistTrackProvider>(),
                provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<PlaylistService>>()
            ))
            .AddSingleton(provider => new PlaylistQueryService(
                provider.GetRequiredService<MelodiasMario.Interface.Service.Persistence.Playlists.IPlaylistRepository>(),
                provider.GetRequiredService<MelodiasMario.Interface.Service.Persistence.Playlists.IPlaylistTrackRepository>(),
                provider.GetRequiredService<PlaylistTrackDisplayMapper>(),
                provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<PlaylistService>>()
            ))
            .AddSingleton(provider => new PlaylistMutationService(
                provider.GetRequiredService<MelodiasMario.Interface.Service.Persistence.Playlists.IPlaylistRepository>(),
                provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<PlaylistOptions>>().Value,
                provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<PlaylistService>>(),
                provider.GetRequiredService<MelodiasMario.Interface.Service.Persistence.Guilds.IGuildDataRepository>()
            ))
            .AddSingleton(provider => new PlaylistTrackMutationService(
                provider.GetRequiredService<MelodiasMario.Interface.Service.Persistence.Playlists.IPlaylistRepository>(),
                provider.GetRequiredService<MelodiasMario.Interface.Service.Persistence.Playlists.IPlaylistTrackRepository>(),
                provider.GetRequiredService<IPlaylistTrackProvider>(),
                provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<PlaylistOptions>>().Value,
                provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<PlaylistService>>(),
                provider.GetRequiredService<MelodiasMario.Interface.Service.Persistence.Guilds.IGuildDataRepository>()
            ))
            .AddSingleton<IPlaylistService>(provider => new PlaylistService(
                provider.GetRequiredService<PlaylistQueryService>(),
                provider.GetRequiredService<PlaylistMutationService>(),
                provider.GetRequiredService<PlaylistTrackMutationService>()
            ))
            .AddSingleton<ITrackSearchResolverService, TrackSearchResolverService>();
    }
}
