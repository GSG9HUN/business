using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Text.Json;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.MobileGateway.Clients.Constants;
using MelodiasMario.MobileGateway.Core.Discovery;
using MelodiasMario.MobileGateway.Core.GuildSettings;
using MelodiasMario.MobileGateway.Core.Playback;
using MelodiasMario.MobileGateway.Core.Playlists;
using MelodiasMario.MobileGateway.Endpoints;
using MelodiasMario.MobileGateway.Features.GuildSettings;
using MelodiasMario.MobileGateway.Handlers.Discovery;
using MelodiasMario.MobileGateway.Handlers.GuildSettings;
using MelodiasMario.MobileGateway.Infrastructure.Clients;
using MelodiasMario.MobileGateway.Public.Endpoints;
using MelodiasMario.MobileGateway.Public.Realtime.Listening;
using MelodiasMario.MobileGateway.Public.Realtime.Publishing.Interface;
using MelodiasMario.MobileGateway.Public.Realtime.Snapshots.Interface;
using MelodiasMario.MobileGateway.Public.Validation;
using MelodiasMario.MobileGateway.Realtime;
using MelodiasMario.MobileGateway.Realtime.Listening;
using MelodiasMario.MobileGateway.Realtime.Publishing;
using MelodiasMario.MobileGateway.Realtime.Snapshots;
using MelodiasMario.MobileGateway.Services.MusicSearch;
using MelodiasMario.MobileGateway.Services.Playback;
using MelodiasMario.MobileGateway.Snapshots.Playback;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using HttpConstants = MelodiasMario.InternalHttp.Constants.AppConstants;

namespace MelodiasMario.MobileGateway;

/// <summary>
/// Contains the registration and mapping logic for the mobile gateway API.
/// </summary>
public static class MobileApi
{
    private const string SigningKeySetting = "APP_AUTH_SIGNING_KEY";
    private const string IssuerSetting = "APP_AUTH_ISSUER";
    private const string AudienceSetting = "APP_AUTH_AUDIENCE";
    private const string RedirectUriSetting = "DISCORD_OAUTH_ANDROID_REDIRECT_URI";
    private const string AccessTokenParameter = "access_token";
    private const string HubRoute = "/hubs/mobile";
    private const string ApiRoute = "/api";
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan RealtimeTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan TokenClockSkew = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Registers the mobile gateway API services with the specified service collection and configuration.
    /// </summary>
    /// <param name="services">The service collection to register the services with.</param>
    /// <param name="configuration">The configuration to use for service registration.</param>
    /// <exception cref="InvalidOperationException">Thrown when a required configuration value is missing.</exception>
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddTransient<OperationHeaderHandler>();
        InternalClientsRegistration.Register(services, configuration);

        services.AddHealthChecks();
        services.AddMusicSearch(configuration);

        foreach (var name in new[] { InternalServiceNames.Identity, GatewayClientNames.DiscoveryContent, InternalServiceNames.Playlists })
        {
            var internalClient = services.AddHttpClient(name, client =>
            {
                client.Timeout = name == GatewayClientNames.DiscoveryContent
                    ? GatewayClientLimits.DiscoveryTimeout
                    : GatewayClientLimits.RequestTimeout;
                client.MaxResponseContentBufferSize = GatewayClientLimits.MaximumResponseBytes;
            })
                .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
                {
                    AllowAutoRedirect = false,
                    UseCookies = false,
                    ConnectTimeout = ConnectTimeout
                })
                .RemoveAllLoggers();

            if (name is InternalServiceNames.Playlists or GatewayClientNames.DiscoveryContent)
            {
                internalClient.AddHttpMessageHandler<OperationHeaderHandler>();
            }
        }

        services.AddHttpClient(GatewayClientNames.UserRealtime, client => { client.Timeout = RealtimeTimeout; })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                ConnectTimeout = ConnectTimeout
            }
            ).RemoveAllLoggers();

        services.AddSingleton<UserRealtimeSubscriptions>();
        services.AddSingleton<UserRealtimeClient>();
        services.AddHostedService<UserRealtimeWorker>();
        services.AddSingleton<PlaylistRealtimeClient>();
        services.AddScoped<PlaylistEventConsumer>();
        services.AddHostedService<PlaylistEventWorker>();

        services.AddScoped<IdentityClient>()
            .AddScoped<PlaylistClient>()
            .AddScoped<PlaybackOwnerClient>()
            .AddScoped<ITrackDecoder>(provider => provider.GetRequiredService<PlaybackOwnerClient>())
            .AddScoped<IQueueCapture>(provider => provider.GetRequiredService<PlaybackOwnerTransport>())
            .AddScoped<IPlaylistCatalog>(provider => provider.GetRequiredService<PlaylistClient>())
            .AddScoped<ICurrentTrackReader, PlaybackTrackReader>()
            .AddScoped<ITrackDiscovery, TrackDiscoveryClient>()
            .AddScoped<IGuildSettingsOwner, GuildSettingsOwner>()
            .AddScoped<UpdateGuildSettings>()
            .AddScoped<DiscoveryService>()
            .AddScoped<PlaylistQueryService>()
            .AddScoped<SaveQueuePlaylist>()
            .AddScoped<MobileCommandClient>()
            .AddScoped<RequesterDisplayNameResolver>()
            .AddScoped<QueueSnapshotService>()
            .AddScoped<PlaybackSnapshotService>()
            .AddScoped<IRealtimeSnapshotProvider, RealtimeSnapshotProvider>()
            .AddScoped<IGuildRealtimePublisher, GuildRealtimePublisher>()
            .AddScoped<BotControlRealtimePublisher>()
            .AddSingleton<PlaybackSubscriptions>()
            .AddScoped<PlaybackEventConsumer>()
            .AddHostedService<PlaybackEventWorker>();

        string Required(string key) => configuration[key] is { } value && !string.IsNullOrWhiteSpace(value)
            ? value : throw new InvalidOperationException($"Missing {key}.");
        var jwtKey = Required(SigningKeySetting);
        var issuer = Required(IssuerSetting);
        var audience = Required(AudienceSetting);

        _ = Required(RedirectUriSetting);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = issuer,
                    ValidateAudience = true,
                    ValidAudience = audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                    ValidateLifetime = true,
                    ClockSkew = TokenClockSkew
                };

                options.Events = new JwtBearerEvents()
                {
                    OnTokenValidated = context =>
                    {
                        if (!ulong.TryParse(context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var id)
                            || id == HttpConstants.InvalidId)
                        {
                            context.Fail("Invalid authenticated user.");
                        }
                        return Task.CompletedTask;
                    },
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query[AccessTokenParameter];
                        var path = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(accessToken)
                            && path.StartsWithSegments(HubRoute))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization();
        services.AddSignalR();
    }

    /// <summary>
    /// Maps the mobile gateway API endpoints to the specified web application.
    /// </summary>
    /// <param name="app">The web application to map the endpoints to.</param>
    public static void Map(WebApplication app)
    {
        app.Use(async (http, next) =>
        {
            try
            {
                await next(http);
            }
            catch (Exception error) when (!http.Response.HasStarted && !http.RequestAborted.IsCancellationRequested
                && error is BadHttpRequestException or HttpRequestException or OperationCanceledException or JsonException)
            {
                http.Response.Clear();
                http.Response.Headers.CacheControl = InternalHttpDefaults.NoStore;
                http.Response.StatusCode = error switch
                {
                    BadHttpRequestException bad => bad.StatusCode,
                    PlaybackUnavailableException => StatusCodes.Status503ServiceUnavailable,
                    OperationCanceledException => StatusCodes.Status504GatewayTimeout,
                    _ => StatusCodes.Status502BadGateway
                };
            }
        });
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();
        app.Use(async (http, next) =>
        {
            RealtimeMetrics.RecordRead(http);
            await next(http);
        });

        app.MapHub<MobileUpdatesHub>(HubRoute, options => options.CloseOnAuthenticationExpiration = true)
            .RequireAuthorization();

        var api = app.MapGroup(ApiRoute);
        api.MapGuildEndpoints()
            .MapProfileEndpoints()
            .MapAuthEndpoints()
            .MapPlayerEndpoints()
            .MapPlaybackEndpoints()
            .MapCommandEndpoints()
            .MapPlaylistEndpoints()
            .MapStatusEndpoints()
            .MapQueueEndpoints()
            .MapMusicSearchEndpoints()
            .MapDiscoveryEndpoints()
            .MapGuildSettingsEndpoints<GuildIdValidationFilter>(GuildSettingsHandlers.GetAsync, GuildSettingsHandlers.UpdateAsync);
    }
}
