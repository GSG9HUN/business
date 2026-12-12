using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MelodiasMario.Discovery.Api.Search;
using MelodiasMario.Discovery.Api.Security;
using MelodiasMario.Discovery.Contracts.Search;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Core.Search.UseCases;
using MelodiasMario.Discovery.Infrastructure.Search;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playback.Infrastructure.Clients;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class DiscoverySearchTests
{
    private const string Search = "/internal/v1/guilds/123/music-search";
    private const string Picker = "/internal/v1/me/search-picker";
    private static readonly byte[] Playback = Enumerable.Range(1, 32).Select(value => (byte)value).ToArray();
    private static readonly byte[] Gateway = Enumerable.Range(33, 32).Select(value => (byte)value).ToArray();

    [Fact]
    public async Task PlaybackCanOnlyChangeItsSignedSubject()
    {
        await using var app = await StartAsync();
        var settings = InternalClientSettings.Read(app.Configuration, "playback", "discovery");
        var picker = new DiscoveryServiceClient(app.Services.GetRequiredService<IHttpClientFactory>(), settings);
        Assert.True(await picker.ConfigurePickerAsync(42, true, default));
        Assert.False(await picker.ConfigurePickerAsync(43, null, default));

        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", settings.CreateToken(subject: 42));
        using var missing = await client.PutAsJsonAsync(Picker, new
        {
            userId = 43
        });
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.True(await picker.ConfigurePickerAsync(42, null, default));

        client.DefaultRequestHeaders.Authorization = new("Bearer", InternalTokenIssuer.Create("mobile-gateway", "discovery", Gateway, subject: 42));
        using var denied = await client.PutAsJsonAsync(Picker, new SearchPickerSetting(false));
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.True(await picker.ConfigurePickerAsync(42, null, default));
    }

    [Fact]
    public async Task OnlyGatewayForSignedGuildMaySearch()
    {
        await using var app = await StartAsync();
        using var client = app.GetTestClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Search + "/capabilities")).StatusCode);
        client.DefaultRequestHeaders.Authorization = new("Bearer", InternalTokenIssuer.Create("playback", "discovery", Playback, new InternalActor(42, 123)));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Search + "/capabilities")).StatusCode);
        client.DefaultRequestHeaders.Authorization = Authorize(456);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Search + "/capabilities")).StatusCode);
        client.DefaultRequestHeaders.Authorization = Authorize(123);
        var capabilities = await client.GetFromJsonAsync<MusicSearchCapabilityResponse[]>(Search + "/capabilities");
        Assert.All(capabilities!, item => Assert.False(item.SupportsTrackSearch));
    }

    [Theory]
    [InlineData("unknown", "track", 400, "InvalidProvider")]
    [InlineData("ytsearch", "track", 422, "ProviderDisabled")]
    [InlineData("sptfy", "album", 400, "InvalidKind")]
    public async Task InvalidSearchDoesNotContactNode(string provider, string kind, int status, string code)
    {
        await using var app = await StartAsync(_ => throw new InvalidOperationException());
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = Authorize(123);
        using var response = await client.PostAsJsonAsync(Search, new SearchRequest(provider, kind, "query", null));
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal(code, (await response.Content.ReadFromJsonAsync<MusicSearchErrorResponse>())!.ErrorCode);
    }

    [Theory]
    [InlineData(0, 504, "ProviderTimeout")]
    [InlineData(401, 503, "ProviderUnavailable")]
    [InlineData(500, 502, "ProviderFailure")]
    [InlineData(200, 502, "InvalidProviderResponse")]
    [InlineData(429, 429, "ProviderRateLimited")]
    public async Task ProviderFailuresCrossHttpBoundary(int upstream, int status, string code)
    {
        await using var app = await StartAsync(_ => upstream == 0 ? throw new TaskCanceledException() :
            new HttpResponseMessage((HttpStatusCode)upstream)
            {
                Content = new StringContent("invalid"),
                Headers = { RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(17)) }
            });
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = Authorize(123);
        using var response = await client.PostAsJsonAsync(Search, new SearchRequest("sptfy", "track", "test", null));
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal(code, (await response.Content.ReadFromJsonAsync<MusicSearchErrorResponse>())!.ErrorCode);
        if (status == 429)
        {
            Assert.Equal(TimeSpan.FromSeconds(17), response.Headers.RetryAfter?.Delta);
        }
    }

    [Fact]
    public async Task SearchUsesProviderPrefixDeduplicatesAndCachesNodeCapabilities()
    {
        var infoCalls = 0;
        await using var app = await StartAsync(request =>
        {
            Assert.Equal("fixture", request.Headers.GetValues("Authorization").Single());
            if (request.RequestUri!.AbsolutePath == "/v4/info")
            {
                infoCalls++;
                return new HttpResponseMessage { Content = JsonContent.Create(new { sourceManagers = new[] { "spotify" }, plugins = Array.Empty<object>() }) };
            }

            Assert.Equal("/v4/loadtracks?identifier=spsearch%3Aa%20%26%20b", request.RequestUri.PathAndQuery);
            var track = new
            {
                info = new
                {
                    uri = "https://open.spotify.com/track/1",
                    title = "Song",
                    length = 42500
                }
            };
            return new HttpResponseMessage { Content = JsonContent.Create(new { loadType = "search", data = new[] { track, track } }) };
        });
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = Authorize(123);
        using var unsupported = await client.PostAsJsonAsync(Search, new SearchRequest("sptfy", "playlist", "test", null));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, unsupported.StatusCode);
        using var result = await client.PostAsJsonAsync(Search, new SearchRequest(" SPTFY ", "track", " a & b ", null));
        result.EnsureSuccessStatusCode();
        var track = Assert.Single((await result.Content.ReadFromJsonAsync<MusicSearchResponse>())!.Results);
        Assert.True(track.CanEnqueue);
        Assert.Equal(42, track.DurationSeconds);
        Assert.Equal("https://open.spotify.com/track/1", track.CanonicalUrl);
        Assert.Equal(1, infoCalls);
    }

    [Fact]
    public async Task PlaylistSearchRequiresNodePluginAndUsesLoadSearch()
    {
        await using var app = await StartAsync(request =>
        {
            if (request.RequestUri!.AbsolutePath == "/v4/info")
            {
                return new HttpResponseMessage
                {
                    Content = JsonContent.Create(new { sourceManagers = new[] { "spotify" }, plugins = new[] { new { name = "lavasearch-plugin" } } })
                };
            }

            Assert.Equal("/v4/loadsearch?query=spsearch%3Amix&types=playlist", request.RequestUri.PathAndQuery);
            var playlist = new
            {
                info = new
                {
                    name = "Mix"
                },
                pluginInfo = new
                {
                    url = "https://open.spotify.com/playlist/1",
                    totalTracks = 10
                }
            };
            return new HttpResponseMessage { Content = JsonContent.Create(new { playlists = new[] { playlist } }) };
        });
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = Authorize(123);

        using var result = await client.PostAsJsonAsync(Search, new SearchRequest("sptfy", "playlist", "mix", null));

        result.EnsureSuccessStatusCode();
        var playlist = Assert.Single((await result.Content.ReadFromJsonAsync<MusicSearchResponse>())!.Results);
        Assert.True(playlist.CanEnqueue);
        Assert.Equal(10, playlist.ItemCount);
    }

    [Fact]
    public async Task CancelledSearchDoesNotConsumeProviderBudget()
    {
        await using var app = await StartAsync();
        var search = app.Services.GetRequiredService<SearchMusicUseCase>();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            search.ExecuteAsync("sptfy", "track", "test", null, new CancellationToken(true)));
        var quota = app.Services.GetRequiredService<MusicSearchQuota>();
        for (var index = 0; index < 120; index++)
        {
            quota.Acquire("sptfy");
        }

        var error = Assert.Throws<MusicSearchException>(() => quota.Acquire("sptfy"));
        Assert.Equal(429, error.StatusCode);
        Assert.Equal(60, error.RetryAfterSeconds);
        quota.Acquire("ytsearch");
    }

    private static AuthenticationHeaderValue Authorize(ulong guildId) =>
        new("Bearer", InternalTokenIssuer.Create("mobile-gateway", "discovery", Gateway, new InternalActor(42, guildId)));

    private static async Task<WebApplication> StartAsync(Func<HttpRequestMessage, HttpResponseMessage>? send = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["InternalAuth:Enabled"] = "true",
            ["InternalAuth:Callers:playback"] = Convert.ToBase64String(Playback),
            ["InternalAuth:Callers:mobile-gateway"] = Convert.ToBase64String(Gateway),
            ["InternalClients:discovery:BaseAddress"] = "https://localhost",
            ["InternalClients:discovery:Key"] = Convert.ToBase64String(Playback),
            ["MusicSearch:Password"] = send is null ? "" : "fixture",
            ["MusicSearch:Providers:ytsearch:Enabled"] = "false",
            ["MusicSearch:Providers:sptfy:Enabled"] = "true",
            ["MusicSearch:Providers:sptfy:CanEnqueue"] = "true",
            ["MusicSearch:Providers:sptfy:PlaylistSearch"] = "true"
        });
        InternalRequestAuthentication.Register(builder.Services, builder.Configuration);
        builder.Services.AddSearchOptions(builder.Configuration).AddSearchProvider();
        builder.Services.AddSingleton<ISearchSettingsRepository, Settings>();
        builder.Services.AddSingleton<ConfigureSearchPickerUseCase>();
        builder.Services.AddHttpClient(nameof(LavalinkSearchClient)).ConfigurePrimaryHttpMessageHandler(() =>
            new StubHttpMessageHandler((request, _) => Task.FromResult(send!(request))));
        WebApplication? app = null;
        builder.Services.AddHttpClient("discovery-picker").ConfigurePrimaryHttpMessageHandler(() => app!.GetTestServer().CreateHandler());
        app = builder.Build();
        InternalRequestAuthentication.Map(app);
        app.MapSearchPicker();
        app.MapDiscoverySearch();
        await app.StartAsync();
        return app;
    }

    private sealed class Settings : ISearchSettingsRepository
    {
        private readonly Dictionary<ulong, bool> _values = [];

        public Task<bool> GetPickerAsync(ulong userId, CancellationToken cancellationToken) => Task.FromResult(_values.GetValueOrDefault(userId));

        public Task SetPickerAsync(ulong userId, bool enabled, CancellationToken cancellationToken)
        {
            _values[userId] = enabled;
            return Task.CompletedTask;
        }
    }
}
