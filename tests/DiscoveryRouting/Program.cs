using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Lavalink4NET;
using MelodiasMario.Discovery.Core.Favorites;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Infrastructure.Search;
using MelodiasMario.Playback.Core.Discovery;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Discovery;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Events;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Lifecycle;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Playback;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Search;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Tracks;
using MelodiasMario.Playback.Host.Runtime.Music.Discovery;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using MelodiasMario.Playback.Infrastructure.Clients;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.Tokens;
using Moq;

var mode = args.Single();
if (mode is "identity" or "playback")
{
    await GatewayOwners.RunAsync(mode);
    return;
}

var origin = Required("DISCOVERY_ORIGIN");
using var http = new HttpClient { BaseAddress = new Uri(origin), Timeout = TimeSpan.FromSeconds(4) };
var expected = mode == "unready" ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK;
await WaitForStatusAsync(http, expected);
if (mode == "unready")
{
    return;
}

using var gateway = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
{
    BaseAddress = new Uri(Required("GATEWAY_ORIGIN")),
    Timeout = TimeSpan.FromSeconds(10)
};
if (mode == "write")
{
    foreach (var owner in new[] { "identity", "playback" })
    {
        using var fixture = new HttpClient { BaseAddress = new Uri($"http://{owner}-fixture:8080"), Timeout = TimeSpan.FromSeconds(4) };
        await WaitForStatusAsync(fixture, HttpStatusCode.OK);
        using var unsigned = owner == "identity"
            ? await fixture.PostAsync("/internal/v1/identity/guilds/access", null)
            : await fixture.GetAsync("/internal/v1/playback/views/read/state/123");
        Check(unsigned.StatusCode == HttpStatusCode.Unauthorized, $"unsigned {owner} request");
    }
}
await WaitForStatusAsync(gateway, HttpStatusCode.OK);
await using var playback = CreateClientServices();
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
    var saved = await bot.FindAsync(42, seed, default);
    Check(saved?.Id == 40, "sequence gap");
    Check(await bot.SaveAsync(42, seed with
    {
        Title = "changed"
    }, default) == saved, "duplicate identity");
    using var lyrics = JsonDocument.Parse(await gateway.GetStringAsync("/api/guilds/124/discovery/lyrics"));
    Check(lyrics.RootElement.GetProperty("text").GetString() == "line", "lyrics");
    Check((await bot.RecommendAsync(null, "spotify", "seed", default)).Single() == "candidate", "automatic radio");
    await ExpectProviderErrorAsync(125, 504);
}
else if (mode == "outage")
{
    await ExpectProviderErrorAsync(124, 503);
}
else if (mode != "restart")
{
    throw new ArgumentException("Unknown rehearsal mode.");
}

gateway.DefaultRequestHeaders.Authorization = Authorization("42");
using var current = JsonDocument.Parse(await gateway.GetStringAsync("/api/guilds/123/discovery/current"));
Check(current.RootElement.GetProperty("favoriteId").GetString() == "40", "gateway retained favorite");
Check(await bot.GetAsync(42, 7, default) is null, "removed favorite");
Check(await bot.GetAsync(43, 8, default) is { Title: "untouched" }, "other owner");
Check(await bot.FindAsync(42, seed, default) is { Id: 40, Title: "Mix" }, "retained favorite");
Check(!await picker.ConfigurePickerAsync(42, null, default), "retained picker");
Check(!await picker.ConfigurePickerAsync(ulong.MaxValue, null, default), "full range user");
Console.WriteLine($"Discovery routing verified ({mode}).");

ServiceProvider CreateClientServices()
{
    var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["InternalClients:AllowInsecureHttp"] = "true",
        ["InternalClients:discovery:BaseAddress"] = origin,
        ["InternalClients:discovery:Key"] = Required("DISCOVERY_PLAYBACK_KEY")
    }).Build();
    var services = new ServiceCollection().AddRemoteContent(config).AddRemotePicker(config);
    var provider = services.BuildServiceProvider(validateScopes: true);
    Check(provider.GetService<IFavoriteRepository>() is null && provider.GetService<ISearchSettingsRepository>() is null
        && provider.GetService<LavalinkSearchClient>() is null, "legacy registrations");
    return provider;
}

async Task VerifyCommandsAsync()
{
    Check(await picker.ConfigurePickerAsync(42, null, default), "initial picker");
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
    var client = gateway;
    const string guild = "/api/guilds/123";
    const string search = guild + "/music-search";
    const string favorites = guild + "/discovery/favorites";
    using var anonymous = await client.GetAsync(favorites);
    Check(anonymous.StatusCode == HttpStatusCode.Unauthorized, "anonymous access");
    client.DefaultRequestHeaders.Authorization = Authorization("42");
    using var denied = await client.GetAsync("/api/guilds/456/discovery/current");
    Check(denied.StatusCode == HttpStatusCode.Forbidden && denied.Headers.CacheControl?.NoStore == true, "guild authorization");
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
    Check(!list.RootElement.GetRawText().Contains("encoded", StringComparison.Ordinal), "private track identifier");
    client.DefaultRequestHeaders.Authorization = Authorization("43");
    using var remove = await client.DeleteAsync(favorites + "/40");
    Check(remove.StatusCode == HttpStatusCode.NotFound, "cross-user remove");
    client.DefaultRequestHeaders.Authorization = Authorization("42");
}

static AuthenticationHeaderValue Authorization(string user)
{
    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Required("APP_AUTH_SIGNING_KEY")));
    var token = new JwtSecurityToken("fixture", "mobile", [new Claim("sub", user)],
        expires: DateTime.UtcNow.AddMinutes(2), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
    return new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
}

async Task ExpectProviderErrorAsync(int guildId, int status)
{
    gateway.DefaultRequestHeaders.Authorization = Authorization("42");
    using var response = await gateway.GetAsync($"/api/guilds/{guildId}/discovery/lyrics");
    Check((int)response.StatusCode == status || (mode == "outage" && (int)response.StatusCode == 504), "provider failure status");
    using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    Check(!string.IsNullOrEmpty(body.RootElement.GetProperty("errorCode").GetString()), "provider error code");
}

static async Task WaitForStatusAsync(HttpClient client, HttpStatusCode status)
{
    for (var attempt = 0; attempt < 35; attempt++)
    {
        try
        {
            using var live = await client.GetAsync("/health/live");
            using var ready = await client.GetAsync("/health/ready");
            if (live.IsSuccessStatusCode && ready.StatusCode == status)
            {
                return;
            }
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
        {
            // The host may still be starting.
        }

        await Task.Delay(TimeSpan.FromSeconds(1));
    }

    throw new InvalidOperationException($"{client.BaseAddress} did not reach expected readiness {status}.");
}

static string Required(string name) => Environment.GetEnvironmentVariable(name) ?? throw new InvalidOperationException(name);

static void Check(bool success, string operation)
{
    if (!success)
    {
        throw new InvalidOperationException($"Discovery verification failed for {operation}.");
    }
}
