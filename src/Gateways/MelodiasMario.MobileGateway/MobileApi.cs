using System.Text;
using System.Text.Json;
using API.Endpoints;
using API.Handlers.Discovery;
using API.Handlers.GuildSettings;
using API.Realtime;
using API.Realtime.Listening;
using API.Realtime.Publishing;
using API.Realtime.Publishing.Interface;
using API.Realtime.Snapshots;
using API.Realtime.Snapshots.Interface;
using API.Services.MusicSearch;
using API.Validation;
using MelodiasMario.MobileGateway.Features.GuildSettings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace MelodiasMario.MobileGateway;

public static class MobileApi
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        if (!configuration.GetValue<bool>("InternalClients:Enabled"))
        {
            throw new InvalidOperationException("The mobile API requires the four internal clients.");
        }
        InternalClientsRegistration.Register(services, configuration);
        services.AddHealthChecks();
        services.AddMusicSearch(configuration);
        foreach (var name in new[] { "identity", "discovery-content", "playlists" })
        {
            services.AddHttpClient(name, client =>
            {
                client.Timeout = TimeSpan.FromSeconds(name == "discovery-content" ? 65 : 10);
                client.MaxResponseContentBufferSize = 16 * 1024 * 1024;
            }).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                ConnectTimeout = TimeSpan.FromSeconds(3)
            }).RemoveAllLoggers();
        }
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
