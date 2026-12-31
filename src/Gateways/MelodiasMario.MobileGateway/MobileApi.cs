using System.Text;
using System.Text.Json;
using MelodiasMario.MobileGateway.Endpoints;
using MelodiasMario.MobileGateway.Features.GuildSettings;
using MelodiasMario.MobileGateway.Handlers.Discovery;
using MelodiasMario.MobileGateway.Handlers.GuildSettings;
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

namespace MelodiasMario.MobileGateway;

/// <summary>
/// Contains the registration and mapping logic for the mobile gateway API.
/// </summary>
public static class MobileApi
{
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

        foreach (var name in new[] { "identity", "discovery-content", "playlists" })
        {
            var internalClient = services.AddHttpClient(name, client =>
            {
                client.Timeout = TimeSpan.FromSeconds(name == "discovery-content" ? 65 : 10);
                client.MaxResponseContentBufferSize = 16 * 1024 * 1024;
            })
                .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
                {
                    AllowAutoRedirect = false,
                    UseCookies = false,
                    ConnectTimeout = TimeSpan.FromSeconds(3)
                })
                .RemoveAllLoggers();

            if (name is "playlists" or "discovery-content")
            {
                internalClient.AddHttpMessageHandler<OperationHeaderHandler>();
            }
        }

        services.AddHttpClient("user-realtime", client => { client.Timeout = TimeSpan.FromSeconds(5); })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                ConnectTimeout = TimeSpan.FromSeconds(3)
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
            .AddScoped<TrackDiscoveryClient>()
            .AddScoped<PlaybackTrackReader>()
            .AddScoped<PlaybackOwnerClient>()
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
        var jwtKey = Required("APP_AUTH_SIGNING_KEY");
        var issuer = Required("APP_AUTH_ISSUER");
        var audience = Required("APP_AUTH_AUDIENCE");

        _ = Required("DISCORD_OAUTH_ANDROID_REDIRECT_URI");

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
                    ClockSkew = TimeSpan.FromSeconds(30)
                };

                options.Events = new JwtBearerEvents()
                {
                    OnTokenValidated = context =>
                    {
                        if (!ulong.TryParse(context.Principal?.FindFirst("sub")?.Value, out var id) || id == 0)
                        {
                            context.Fail("Invalid authenticated user.");
                        }
                        return Task.CompletedTask;
                    },
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        var path = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(accessToken)
                            && path.StartsWithSegments("/hubs/mobile"))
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
                http.Response.Headers.CacheControl = "no-store";
                http.Response.StatusCode = error switch
                {
                    BadHttpRequestException bad => bad.StatusCode,
                    PlaybackUnavailableException => 503,
                    OperationCanceledException => 504,
                    _ => 502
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

        app.MapHub<MobileUpdatesHub>("/hubs/mobile", options => options.CloseOnAuthenticationExpiration = true)
            .RequireAuthorization();

        var api = app.MapGroup("/api");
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
