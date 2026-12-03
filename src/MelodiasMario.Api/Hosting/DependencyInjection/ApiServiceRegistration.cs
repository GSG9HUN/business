using API.Hosting.Configuration;
using API.Realtime.Listening;
using API.Realtime.Publishing;
using API.Realtime.Publishing.Interface;
using API.Realtime.Snapshots;
using API.Realtime.Snapshots.Interface;
using API.Security.Jwt;
using API.Services.Auth;
using API.Services.MusicSearch;
using API.Snapshots.Playback;
using API.Snapshots.Playback.Interface;
using MelodiasMario.Application.Authentication.Ports;
using MelodiasMario.Application.Discovery.Ports;
using MelodiasMario.Application.Playlists;
using MelodiasMario.Application.Playlists.Commands;
using MelodiasMario.Application.Playlists.Configuration;
using MelodiasMario.Application.Playlists.Ports;
using MelodiasMario.Application.Queue.Ports;
using MelodiasMario.Application.Queue.Queries;
using MelodiasMario.DependencyInjection;
using MelodiasMario.Infrastructure.Lavalink.Discovery;
using MelodiasMario.Infrastructure.Lavalink.Playlists;
using MelodiasMario.Interface.Service.Persistence.Playlists;
using Microsoft.Extensions.Options;

namespace API.Hosting.DependencyInjection;

/// <summary>Composes API dependencies while preserving registration order and lifetimes.</summary>
internal static class ApiServiceRegistration
{
    /// <summary>Registers the existing API services without starting a bot runtime.</summary>
    internal static void AddApiServices(
        this IServiceCollection services,
        IConfiguration configuration,
        string postgresConnectionString
    )
    {
        services.AddOpenApi();
        services.AddPersistenceServices(postgresConnectionString);
        services.AddOptions<PlaylistOptions>();
        services.AddMemoryCache();
        services.AddScoped<QueueQueryService>();
        services.AddSingleton<IPlaylistSnapshotTrackDecoder, PlaylistSnapshotTrackDecoder>();
        services.AddSingleton(provider => new CreatePlaylistFromQueueUseCase(
            provider.GetRequiredService<IQueueReader>(),
            provider.GetRequiredService<IPlaylistRepository>(),
            provider.GetRequiredService<IPlaylistSnapshotTrackDecoder>(),
            provider.GetRequiredService<IOptions<PlaylistOptions>>().Value
        ));
        services.AddSingleton(provider => new PlaylistCatalogService(
            provider.GetRequiredService<IPlaylistRepository>(),
            provider.GetRequiredService<IPlaylistTrackRepository>(),
            provider.GetRequiredService<IOptions<PlaylistOptions>>().Value
        ));
        services.AddMusicSearch(configuration);
        services.AddSingleton<IDiscoveryTrackCodec, LavalinkDiscoveryTrackCodec>();
        services.AddTransient<MelodiasMario.Application.Discovery.Favorites.FavoriteService>();
        services.AddTransient<MelodiasMario.Application.Discovery.Lyrics.LyricsService>();
        services.AddTransient<MelodiasMario.Application.Discovery.Recommendations.RecommendationService>();
        services.AddTransient<HttpDiscoveryProvider>();
        services.AddTransient<ILyricsProvider>(provider => provider.GetRequiredService<HttpDiscoveryProvider>());
        services.AddTransient<IRecommendationProvider>(provider => provider.GetRequiredService<HttpDiscoveryProvider>());

        services.AddOptions<AppAuthOptions>()
            .Bind(configuration.GetSection(ApiStartupConstants.AppAuthSection))
            .Validate(options => !string.IsNullOrWhiteSpace(options.SigningKey)
                && !string.IsNullOrWhiteSpace(options.Issuer)
                && !string.IsNullOrWhiteSpace(options.Audience), "AppAuth settings are required.")
            .ValidateOnStart();
        services.AddOptions<DiscordOAuthOptions>()
            .Bind(configuration.GetSection(ApiStartupConstants.DiscordOAuthSection))
            .Validate(options => !string.IsNullOrWhiteSpace(options.ClientId)
                && !string.IsNullOrWhiteSpace(options.ClientSecret)
                && !string.IsNullOrWhiteSpace(options.RedirectUri)
                && !string.IsNullOrWhiteSpace(options.AndroidRedirectUri), "DiscordOAuth settings are required.")
            .ValidateOnStart();

        services.AddScoped<API.Services.Playback.RequesterDisplayNameResolver>();
        services.AddHttpClient<DiscordOAuthService>();
        services.AddSingleton<AppTokenService>()
            .AddSingleton<OAuthStateStore>()
            .AddScoped<IRealtimeSnapshotProvider, RealtimeSnapshotProvider>()
            .AddScoped<IBotControlRealtimePublisher, BotControlRealtimePublisher>()
            .AddScoped<IGuildRealtimePublisher, GuildRealtimePublisher>()
            .AddScoped<IPlaybackSnapshotService, PlaybackSnapshotService>()
            .AddSingleton(Options.Create(new PostgresRealtimeOptions(postgresConnectionString)))
            .AddSingleton<AuthTicketStore>()
            .AddHostedService<MobileRealtimePostgresListener>();

        services.AddScoped<MelodiasMario.Application.Authentication.AuthenticationService>();
        services.AddScoped<MelodiasMario.Application.Users.ProfileService>();
        services.AddScoped<MelodiasMario.Application.Guilds.Queries.GuildQueryService>();
        services.AddScoped<MelodiasMario.Application.Status.Queries.StatusQueryService>();
        services.AddTransient<IDiscordOAuthProvider>(provider => provider.GetRequiredService<DiscordOAuthService>());
        services.AddSingleton<IAuthenticationTokenService>(provider => provider.GetRequiredService<AppTokenService>());
        services.AddSingleton<IOAuthStateStore>(provider => provider.GetRequiredService<OAuthStateStore>());
        services.AddSingleton<IAuthTicketStore>(provider => provider.GetRequiredService<AuthTicketStore>());

        services.AddApiJwt(configuration);
        services.AddAuthorization();
        services.AddSignalR();
    }
}
