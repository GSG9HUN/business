using System.Net;
using System.Security.Claims;
using System.Text.Json;
using API.Endpoints;
using API.Services.MusicSearch;
using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.Localization;
using DC_bot.Interface.Service.Music.Discovery;
using DC_bot.Interface.Service.Music.Events;
using DC_bot.Interface.Service.Music.Lifecycle;
using DC_bot.Interface.Service.Music.Playback;
using DC_bot.Interface.Service.Music.Search;
using DC_bot.Interface.Service.Music.Tracks;
using DC_bot.Interface.Service.Persistence.MobileApps;
using DC_bot.Interface.Service.Presentation;
using DC_bot.Repositories.Discovery;
using DC_bot.Service.Music.Discovery;
using DC_bot.Service.Music.Lifecycle.Sessions;
using DC_bot.Startup.DependencyInjection;
using Lavalink4NET;
using MelodiasMario.Discovery.Core.Favorites;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Infrastructure.Search;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using MelodiasMario.Playback.Core.Discovery;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using MelodiasMario.Playback.Core.DiscoveryIntegration.UseCases;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

var mode = args.Single();
var origin = Required("DISCOVERY_ORIGIN");
using var http = new HttpClient { BaseAddress = new Uri(origin), Timeout = TimeSpan.FromSeconds(4) };
var expected = mode == "unready" ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK;
await WaitForStatusAsync(expected);
if (mode == "unready")
{
    return;
}

await using var gateway = CreateClientServices(true);
await using var playback = CreateClientServices(false);
var mobile = gateway.GetRequiredService<IDiscoveryClient>();
var bot = playback.GetRequiredService<IDiscoveryClient>();
var picker = playback.GetRequiredService<ISearchPickerClient>();
var seed = new TrackSeed("youtube", "new", "encoded", "Mix", "Artist", "https://youtu.be/new");
var message = new Mock<IDiscordMessage>();
message.SetupGet(item => item.Channel.Guild.Id).Returns(123);
message.SetupGet(item => item.Author.Id).Returns(42);

if (mode == "write")
{
    await VerifyCommandsAsync();
    await VerifyPublicRoutesAsync();
    var saved = await mobile.FindAsync(42, seed, default);
    Check(saved?.Id == 40, "sequence gap");
    Check(await bot.SaveAsync(42, seed with
    {
        Title = "changed"
    }, default) == saved, "duplicate identity");
    Check(!await mobile.RemoveAsync(43, 40, default), "cross-user remove");
    Check(await mobile.GetLyricsAsync(42, "track", default) == "line", "lyrics");
    Check((await bot.RecommendAsync(null, "spotify", "seed", default)).Single() == "candidate", "automatic radio");
    await ExpectProviderErrorAsync("slow", 504);
}
else if (mode == "outage")
{
    await ExpectProviderErrorAsync("track", 503);
}
else if (mode != "restart")
{
    throw new ArgumentException("Unknown rehearsal mode.");
}

Check(await mobile.GetAsync(42, 7, default) is null, "removed favorite");
Check(await mobile.GetAsync(43, 8, default) is { Title: "untouched" }, "other owner");
Check(await bot.FindAsync(42, seed, default) is { Id: 40, Title: "Mix" }, "retained favorite");
Check(!await picker.ConfigurePickerAsync(42, null, default), "retained picker");
Check(!await picker.ConfigurePickerAsync(ulong.MaxValue, null, default), "full range user");
Console.WriteLine($"Discovery routing verified ({mode}).");

IConfiguration ClientConfiguration(bool mobileApi) =>
    new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["DiscoveryOwner:RemoteEnabled"] = "true",
        ["InternalClients:AllowInsecureHttp"] = "true",
        ["InternalClients:discovery:BaseAddress"] = origin,
        ["InternalClients:discovery:Key"] = Required(mobileApi ? "DISCOVERY_MOBILE_KEY" : "DISCOVERY_PLAYBACK_KEY")
    }).Build();

ServiceProvider CreateClientServices(bool mobileApi)
{
    var config = ClientConfiguration(mobileApi);
    var services = new ServiceCollection().AddDiscoveryContent(config, mobileApi);
    if (mobileApi)
    {
        services.AddMusicSearch(config);
    }
    else
    {
        services.AddSearchPicker(config);
    }

    var provider = services.BuildServiceProvider(validateScopes: true);
    Check(provider.GetService<IFavoriteRepository>() is null && provider.GetService<ISearchSettingsRepository>() is null
        && provider.GetService<LavalinkSearchClient>() is null, "legacy registrations");
    return provider;
}

async Task VerifyCommandsAsync()
{
    Check(await picker.ConfigurePickerAsync(42, null, default), "imported picker");
    var sessions = new GuildPlaybackSessions();
    var localization = Mock.Of<ILocalizationService>();
    var searchPicker = new SearchPickerHandler(picker, sessions, localization, NullLogger<SearchPickerHandler>.Instance, Mock.Of<IResponseBuilder>());
    Check((await searchPicker.ConfigureAsync(message.Object, "off")).Success, "picker off");
    var favorites = new FavoriteService(bot, Mock.Of<IAudioService>(), Mock.Of<ITrackSearchResolverService>(), Mock.Of<ITrackSerializer>(),
        sessions, Mock.Of<IPlayerConnectionService>(), Mock.Of<IPlaybackEventHandlerService>(), Mock.Of<ITrackPlaybackService>(),
        Mock.Of<IRecommendationService>(), localization);
    var list = await favorites.ExecuteAsync(message.Object, "list");
    Check(list.Pagination?.InitialContent?.TotalItems == 1, "Discord favorite list");
    Check((await bot.GetAsync(42, 7, default))?.Title == "Mix, \"ő\"\nline", "quoted title");
    Check((await favorites.ExecuteAsync(message.Object, "remove 7")).Success, "Discord remove");
}

async Task VerifyPublicRoutesAsync()
{
    var builder = WebApplication.CreateBuilder();
    builder.WebHost.UseTestServer();
    var config = ClientConfiguration(true);
    builder.Services.AddAuthorization();
    builder.Services.AddMusicSearch(config).AddDiscoveryContent(config, mobileApi: true);
    builder.Services.AddSingleton(Mock.Of<IMobileAppUserRepository>());
    var access = new Mock<ICheckGuildAccessUseCase>(MockBehavior.Strict);
    access.Setup(item => item.ExecuteAsync(42, 123, It.IsAny<CancellationToken>())).ReturnsAsync(GuildAccessStatus.Allowed);
    access.Setup(item => item.ExecuteAsync(42, 456, It.IsAny<CancellationToken>())).ReturnsAsync(GuildAccessStatus.PremiumRequired);
    builder.Services.AddSingleton(access.Object);
    var snapshot = new Mock<ICurrentTrackReader>(MockBehavior.Strict);
    snapshot.Setup(item => item.CaptureAsync(123, It.IsAny<CancellationToken>())).ReturnsAsync(seed);
    builder.Services.AddSingleton(snapshot.Object);
    builder.Services.AddSingleton<SaveCurrentFavoriteUseCase>();

    await using var app = builder.Build();
    app.UseRouting();
    app.Use(async (context, next) =>
    {
        context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "42")], "fixture"));
        await next();
    });
    app.UseAuthorization();
    app.UseRateLimiter();
    app.MapGroup("/api").MapMusicSearchEndpoints().MapDiscoveryEndpoints();
    await app.StartAsync();
    using var client = app.GetTestClient();
    const string guild = "/api/guilds/123";
    const string search = guild + "/music-search";
    const string favorites = guild + "/discovery/favorites";
    using var denied = await client.GetAsync("/api/guilds/456/discovery/current");
    Check(denied.StatusCode == HttpStatusCode.Forbidden, "guild authorization");
    using var duplicate = await client.GetAsync(search + "?query=a&query=b");
    Check(duplicate.StatusCode == HttpStatusCode.BadRequest, "repeated parameter");
    using var capabilities = JsonDocument.Parse(await client.GetStringAsync(search + "/capabilities"));
    Check(capabilities.RootElement.EnumerateArray().Any(item => item.GetProperty("providerId").GetString() == "ytsearch"
        && item.GetProperty("supportsTrackSearch").GetBoolean()), "public capabilities");
    using var result = JsonDocument.Parse(await client.GetStringAsync(search + "?provider=ytsearch&kind=track&query=test"));
    Check(result.RootElement.GetProperty("results")[0].GetProperty("title").GetString() == "Sample", "signed search");
    using var stale = await client.PostAsync(favorites + "/current?expectedUri=stale", null);
    Check(stale.StatusCode == HttpStatusCode.Conflict, "stale URI");
    using var saved = await client.PostAsync(favorites + "/current?expectedUri=" + Uri.EscapeDataString(seed.Uri!), null);
    saved.EnsureSuccessStatusCode();
    using var json = JsonDocument.Parse(await saved.Content.ReadAsStringAsync());
    Check(json.RootElement.GetProperty("favoriteId").GetString() == "40", "public save");
    using var list = JsonDocument.Parse(await client.GetStringAsync(favorites));
    Check(list.RootElement.GetProperty("tracks")[0].GetProperty("id").GetString() == "40", "public favorite ID");
}

async Task ExpectProviderErrorAsync(string encoded, int status)
{
    try
    {
        await mobile.GetLyricsAsync(42, encoded, default);
        throw new InvalidOperationException("Provider unexpectedly succeeded.");
    }
    catch (DiscoveryUnavailableException error) when (error.StatusCode == status || (mode == "outage" && error.StatusCode == 504))
    {
        // This client surfaces the bounded failure without local fallback.
    }
}

async Task WaitForStatusAsync(HttpStatusCode status)
{
    for (var attempt = 0; attempt < 35; attempt++)
    {
        try
        {
            using var live = await http.GetAsync("/health/live");
            using var ready = await http.GetAsync("/health/ready");
            if (live.IsSuccessStatusCode && ready.StatusCode == status)
            {
                return;
            }
        }
        catch (HttpRequestException)
        {
            // The host may still be starting.
        }

        await Task.Delay(TimeSpan.FromSeconds(1));
    }

    throw new InvalidOperationException($"Discovery did not reach expected readiness {status}.");
}

static string Required(string name) => Environment.GetEnvironmentVariable(name) ?? throw new InvalidOperationException(name);

static void Check(bool success, string operation)
{
    if (!success)
    {
        throw new InvalidOperationException($"Discovery verification failed for {operation}.");
    }
}
