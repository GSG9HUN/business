using System.Text;
using API.Endpoints;
using API.Handlers.Discovery;
using API.Handlers.GuildSettings;
using API.Realtime;
using API.Realtime.Listening;
using API.Realtime.Publishing;
using API.Realtime.Publishing.Interface;
using API.Realtime.Snapshots;
using API.Realtime.Snapshots.Interface;
using API.Services.Identity;
using API.Services.MusicSearch;
using API.Services.Playback;
using API.Snapshots.Playback;
using API.Snapshots.Playback.Interface;
using API.Validation;
using DC_bot.Db;
using DC_bot.DependencyInjection;
using DC_bot.Interface.Service.Persistence.BotControl;
using DC_bot.Interface.Service.Persistence.GuildBotStatus;
using DC_bot.Repositories.Discovery;
using DC_bot.Repositories.MobileApps;
using DC_bot.Repositories.Playback;
using DC_bot.Repositories.Playlists.Remote;
using DotNetEnv;
using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Infrastructure.Authentication;
using MelodiasMario.MobileGateway.Clients;
using MelodiasMario.MobileGateway.Features.GuildSettings;
using MelodiasMario.Playback.Contracts.BotCommands.V1;
using MelodiasMario.Playback.Core.BotCommands.UseCases;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using MelodiasMario.Playback.Core.DiscoveryIntegration.UseCases;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.UseCases;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Status;
using MelodiasMario.Playback.Core.Views;
using MelodiasMario.Playback.Host.BotCommands;
using MelodiasMario.Playback.Infrastructure.Discord;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

LoadDotEnv();

var builder = WebApplication.CreateBuilder(args);
var identityOwnerEnabled = builder.Configuration.GetValue<bool>("IdentityOwner:Enabled");

builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
{
    ["AppAuth:SigningKey"] = GetRequiredEnvironmentVariable("APP_AUTH_SIGNING_KEY"),
    ["AppAuth:Issuer"] = GetRequiredEnvironmentVariable("APP_AUTH_ISSUER"),
    ["AppAuth:Audience"] = GetRequiredEnvironmentVariable("APP_AUTH_AUDIENCE"),
    ["DiscordOAuth:ClientId"] = identityOwnerEnabled ? null : GetRequiredEnvironmentVariable("DISCORD_OAUTH_CLIENT_ID"),
    ["DiscordOAuth:ClientSecret"] = identityOwnerEnabled ? null : GetRequiredEnvironmentVariable("DISCORD_OAUTH_CLIENT_SECRET"),
    ["DiscordOAuth:RedirectUri"] = identityOwnerEnabled ? null : GetRequiredEnvironmentVariable("DISCORD_OAUTH_REDIRECT_URI"),
    ["DiscordOAuth:AndroidRedirectUri"] = GetRequiredEnvironmentVariable("DISCORD_OAUTH_ANDROID_REDIRECT_URI")
});

var postgresHost = GetRequiredEnvironmentVariable("POSTGRES_HOST");
var postgresPort = GetRequiredEnvironmentVariable("POSTGRES_PORT");
var postgresDb = GetRequiredEnvironmentVariable("POSTGRES_DB");
var postgresUser = GetRequiredEnvironmentVariable("POSTGRES_USER");
var postgresPassword = GetRequiredEnvironmentVariable("POSTGRES_PASSWORD");

var postgresConnectionString =
    $"Host={postgresHost};Port={postgresPort};Database={postgresDb};Username={postgresUser};Password={postgresPassword}";

builder.Services.AddOpenApi();
builder.Services.AddPersistenceServices(postgresConnectionString);
builder.Services.ConfigurePlaylistOwner(builder.Configuration, mobileApi: true);
builder.Services.AddSingleton<MelodiasMario.Playback.Core.PlaylistIntegration.IQueueSnapshotReader, API.Handlers.Playlists.PlaybackQueueSnapshotReader>();
builder.Services.AddSingleton<MelodiasMario.Playback.Core.PlaylistIntegration.UseCases.CreatePlaylistFromQueueUseCase>();
builder.Services.AddOptions<DC_bot.Configuration.PlaylistOptions>();

if (!identityOwnerEnabled)
{
    builder.Services.AddIdentityAuthentication();
    builder.Services.AddIdentityProfile();
    builder.Services.AddScoped<IAuthSessionRepository, LegacyAuthSessionRepository>();
    builder.Services.AddScoped<ILoginUserRepository, LegacyLoginUserRepository>();
}

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<GetBotStatusUseCase>();
builder.Services.AddScoped<IBotCommandClient, MobileCommandClient>();
var remotePlayback = builder.Configuration.GetValue<bool>("PlaybackOwner:RemoteEnabled");
if (remotePlayback || builder.Configuration.GetValue<bool>("PlaybackCommands:Enabled"))
{
    PlaybackCommandClient.Register(builder.Services, builder.Configuration);
}
else
{
    builder.Services.AddScoped<SubmitBotCommandUseCase>();
    builder.Services.AddScoped<GetBotCommandStatusUseCase>();
    builder.Services.AddScoped<IPlaybackCommandBridge, PlaybackCommandBridge<BotDbContext>>();
}

builder.Services.AddIdentityRouting(builder.Configuration);
builder.Services.AddMusicSearch(builder.Configuration);
builder.Services.AddDiscoveryContent(builder.Configuration, mobileApi: true);
builder.Services.AddSingleton<ICurrentTrackReader, PlaybackTrackReader>();
builder.Services.AddSingleton<SaveCurrentFavoriteUseCase>();
builder.Services.AddOptions<AppAuthOptions>()
    .Bind(builder.Configuration.GetSection("AppAuth"))
    .Validate(options => !string.IsNullOrWhiteSpace(options.SigningKey)
        && !string.IsNullOrWhiteSpace(options.Issuer)
        && !string.IsNullOrWhiteSpace(options.Audience), "AppAuth settings are required.")
    .ValidateOnStart();
builder.Services.AddOptions<DiscordOAuthOptions>()
    .Bind(builder.Configuration.GetSection("DiscordOAuth"))
    .Validate(options => !string.IsNullOrWhiteSpace(options.AndroidRedirectUri)
        && (identityOwnerEnabled || (!string.IsNullOrWhiteSpace(options.ClientId)
            && !string.IsNullOrWhiteSpace(options.ClientSecret)
            && !string.IsNullOrWhiteSpace(options.RedirectUri))), "DiscordOAuth settings are required.")
    .ValidateOnStart();

builder.Services.AddScoped<API.Services.Playback.RequesterDisplayNameResolver>();
builder.Services.AddScoped<API.Services.Playback.QueueSnapshotService>();
if (remotePlayback)
{
    builder.Services.AddSingleton<PlaybackOwnerClient>();
    builder.Services.AddSingleton<IPlaybackView>(sp => sp.GetRequiredService<PlaybackOwnerClient>());
    builder.Services.AddSingleton<IQueueView>(sp => sp.GetRequiredService<PlaybackOwnerClient>());
    builder.Services.AddSingleton<IGuildStatusReader>(sp => sp.GetRequiredService<PlaybackOwnerClient>());
    builder.Services.AddSingleton<IGuildSettingsReader>(sp => sp.GetRequiredService<PlaybackOwnerClient>());
    builder.Services.AddSingleton<IGuildSettingsAccess>(sp => sp.GetRequiredService<PlaybackOwnerClient>());
}
else
{
    builder.Services.AddSingleton<IPlaybackView, PlaybackView>();
    builder.Services.AddSingleton<IQueueView>(sp => sp.GetRequiredService<IQueueRepository>());
    builder.Services.AddSingleton<IGuildStatusReader>(sp => sp.GetRequiredService<IGuildBotStatusRepository>());
    builder.Services.AddScoped<IGuildSettingsReader, GetGuildSettingsUseCase>();
    builder.Services.AddTransient<IGuildSettingsAccess>(provider => new DiscordGuildSettingsClient(
        provider.GetRequiredService<IHttpClientFactory>().CreateClient("GuildSettings"), builder.Configuration["DISCORD_TOKEN"]));
    builder.Services.AddHttpClient("GuildSettings", client => client.Timeout = TimeSpan.FromSeconds(10));
    builder.Services.AddHostedService<MobileRealtimePostgresListener>();
}

builder.Services.AddScoped<IRealtimeSnapshotProvider, RealtimeSnapshotProvider>()
    .AddScoped<IBotControlRealtimePublisher, BotControlRealtimePublisher>()
    .AddScoped<IGuildRealtimePublisher, GuildRealtimePublisher>()
    .AddScoped<IPlaybackSnapshotService, PlaybackSnapshotService>()
    .AddSingleton(Options.Create(new PostgresRealtimeOptions(postgresConnectionString)))
    .AddSingleton<PlaybackSubscriptions>()
    .AddScoped<PlaybackEventConsumer>()
    .AddHostedService<PlaybackEventWorker>();

var jwtKey = builder.Configuration["AppAuth:SigningKey"]
             ?? throw new InvalidOperationException("Missing AppAuth:SigningKey.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["AppAuth:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["AppAuth:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        options.Events = new JwtBearerEvents()
        {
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


builder.Services.AddAuthorization();
builder.Services.AddSignalR();

var app = builder.Build();


if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.Use(async (httpContext, next) =>
{
    try
    {
        await next(httpContext);
    }
    catch (BadHttpRequestException error) when (!httpContext.Response.HasStarted)
    {
        httpContext.Response.Clear();
        httpContext.Response.Headers.CacheControl = "no-store";
        httpContext.Response.StatusCode = error.StatusCode;
    }
    catch (PlaybackUnavailableException) when (remotePlayback && !httpContext.Response.HasStarted)
    {
        httpContext.Response.Clear();
        httpContext.Response.Headers.CacheControl = "no-store";
        httpContext.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
    }
    catch (IdentityUnavailableException error) when (!httpContext.Response.HasStarted)
    {
        httpContext.Response.Clear();
        httpContext.Response.Headers.CacheControl = "no-store";
        httpContext.Response.StatusCode = error.StatusCode;
    }
});

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHub<MobileUpdatesHub>("/hubs/mobile")
    .RequireAuthorization();

var api = app.MapGroup("/api");
api.MapGuildEndpoints()
    .MapProfileEndpoints()
    .MapAuthEndpoints()
    .MapPlayerEndpoints()
    .MapPlaybackEndpoints()
    .MapCommandEndpoints()
    .MapPlaylistEndpoints(app.Configuration.GetValue<bool>("PlaylistOwner:RemoteEnabled"))
    .MapStatusEndpoints()
    .MapQueueEndpoints()
    .MapMusicSearchEndpoints()
    .MapDiscoveryEndpoints()
    .MapGuildSettingsEndpoints<GuildIdValidationFilter>(GuildSettingsHandlers.GetAsync, GuildSettingsHandlers.UpdateAsync);

app.Run();

static void LoadDotEnv()
{

    foreach (var envPath in GetDotEnvCandidates())
    {
        if (!File.Exists(envPath))
        {
            continue;
        }

        Env.NoClobber()
            .Load(envPath);
        return;
    }

}

static IEnumerable<string> GetDotEnvCandidates()
{

    foreach (var startDirectory in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
    {
        var directory = new DirectoryInfo(startDirectory);

        while (directory is not null)
        {
            yield return Path.Combine(directory.FullName, ".env");
            directory = directory.Parent;
        }

    }

}

static string GetRequiredEnvironmentVariable(string name)
{
    var value = Environment.GetEnvironmentVariable(name);

    return string.IsNullOrWhiteSpace(value)
        ? throw new InvalidOperationException($"Missing required environment variable: {name}.")
        : value;
}
