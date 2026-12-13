using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MelodiasMario.Discovery.Api.Features;
using MelodiasMario.Discovery.Api.Security;
using MelodiasMario.Discovery.Contracts.Recommendations;
using MelodiasMario.Discovery.Contracts.Search;
using MelodiasMario.Discovery.Core.Favorites;
using MelodiasMario.Discovery.Core.Favorites.Models;
using MelodiasMario.Discovery.Infrastructure.Search;
using MelodiasMario.Discovery.Infrastructure.Tracks;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using MelodiasMario.Playback.Infrastructure.Clients;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class DiscoveryContentTests
{
    private static readonly byte[] PlaybackKey = Enumerable.Range(1, 32).Select(value => (byte)value).ToArray();
    private static readonly byte[] GatewayKey = Enumerable.Range(33, 32).Select(value => (byte)value).ToArray();

    [Fact]
    public async Task PlaybackTrackLoadingRequiresASignedUserAndPreservesDuplicatePlaylistEntries()
    {
        const string url = "https://youtu.be/watch?v=one&list=two";
        var calls = 0;
        await using var app = await StartAsync(request =>
        {
            calls++;
            Assert.Equal("/v4/loadtracks?identifier=" + Uri.EscapeDataString(url), request.RequestUri!.PathAndQuery);
            var tracks = new[] { "one", "two", "one", "four", "five", "six" }.Select(encoded => new { encoded });
            return new HttpResponseMessage { Content = JsonContent.Create(new { loadType = "playlist", data = new { tracks } }) };
        });

        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            InternalTokenIssuer.Create("playback", "discovery", PlaybackKey));
        using var denied = await client.PostAsJsonAsync("/internal/v1/playback/tracks", new PlaybackLoadRequest(url, "YouTube"));
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        await Assert.ThrowsAsync<DiscoveryUnavailableException>(() =>
            Client(app, "mobile-gateway").LoadTracksAsync(42, url, "YouTube", default));
        Assert.Equal(0, calls);
        var result = await Client(app, "playback").LoadTracksAsync(42, url, "YouTube", default);
        Assert.True(result.IsPlaylist);
        Assert.Equal(["one", "two", "one", "four", "five", "six"], result.Tracks);
        Assert.Equal(1, calls);
    }

    [Theory]
    [InlineData("artist name", "Spotify", "spsearch:artist name")]
    [InlineData("ytsearch:artist name", "YouTube", "ytsearch:artist name")]
    [InlineData("music", "YouTubeMusic", "ytmsearch:music")]
    public async Task SearchReturnsOnlyTheFiveSelectableCandidates(string query, string mode, string identifier)
    {
        await using var app = await StartAsync(request =>
        {
            Assert.Equal("/v4/loadtracks?identifier=" + Uri.EscapeDataString(identifier), request.RequestUri!.PathAndQuery);
            var data = Enumerable.Range(1, 7).Select(id => new { encoded = $"track{id}" });
            return new HttpResponseMessage { Content = JsonContent.Create(new { loadType = "search", data }) };
        });
        var result = await Client(app, "playback").LoadTracksAsync(42, query, mode, default);
        Assert.False(result.IsPlaylist);
        Assert.Equal(["track1", "track2", "track3", "track4", "track5"], result.Tracks);
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("track")]
    [InlineData("error")]
    public async Task SingleEmptyAndFailedTrackLoadsRemainDistinct(string type)
    {
        await using var app = await StartAsync(_ => new HttpResponseMessage
        {
            Content = JsonContent.Create(new { loadType = type, data = new { encoded = "one" } })
        });
        var playback = Client(app, "playback");
        if (type == "error")
        {
            await Assert.ThrowsAsync<DiscoveryUnavailableException>(() => playback.LoadTracksAsync(42, "artist", "YouTube", default));
            return;
        }

        var result = await playback.LoadTracksAsync(42, "artist", "YouTube", default);
        Assert.Equal(type == "empty" ? Array.Empty<string>() : ["one"], result.Tracks);
    }

    [Fact]
    public async Task GatewayAndPlaybackShareOnlyTheSignedUsersFavorites()
    {
        await using var app = await StartAsync();
        var gateway = Client(app, "mobile-gateway");
        var playback = Client(app, "playback");
        var seed = new TrackSeed("youtube", "video", "original", "Song", "Artist", "https://youtu.be/video");

        var saved = await gateway.SaveAsync(42, seed, default);
        var duplicate = await playback.SaveAsync(42, seed with
        {
            Encoded = "different"
        }, default);

        Assert.Equal(saved, duplicate);
        Assert.Equal("original", saved.TrackIdentifier);
        Assert.Equal(saved, await playback.FindAsync(42, seed, default));
        Assert.Null(await gateway.GetAsync(43, saved.Id, default));
        Assert.False(await gateway.RemoveAsync(43, saved.Id, default));
        Assert.Equal(saved, Assert.Single((await playback.ListAsync(42, 1, true, default)).Items));
        Assert.True(await playback.RemoveAsync(42, saved.Id, default));
        Assert.Empty((await gateway.ListAsync(42, 1, false, default)).Items);
    }

    [Fact]
    public async Task OnlyPlaybackMayRequestAutomaticRadioAndNeverPersonalDataWithoutASubject()
    {
        await using var app = await StartAsync();
        using var client = app.GetTestClient();
        const string favorites = "/internal/v1/me/favorites/1";
        using var anonymous = await client.GetAsync(favorites);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            InternalTokenIssuer.Create("playback", "discovery", PlaybackKey));
        using var denied = await client.DeleteAsync(favorites);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            InternalTokenIssuer.Create("mobile-gateway", "discovery", GatewayKey));
        using var radio = await client.PostAsJsonAsync("/internal/v1/recommendations", new RadioRequest("spotify", "123"));
        Assert.Equal(HttpStatusCode.Forbidden, radio.StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            InternalTokenIssuer.Create("playback", "discovery", PlaybackKey, new InternalActor(42, 123)));
        using var actor = await client.GetAsync(favorites);
        Assert.Equal(HttpStatusCode.Forbidden, actor.StatusCode);
    }

    [Fact]
    public async Task RestProviderHandlesSyncedLyricsAndDeduplicatesRadio()
    {
        await using var app = await StartAsync(request =>
        {
            var path = request.RequestUri!.PathAndQuery;
            if (path == "/v4/lyrics?track=abc%2F%2B%3D")
            {
                return new HttpResponseMessage { Content = JsonContent.Create(new { lines = new[] { new { line = "one" }, new { line = "two" } } }) };
            }

            Assert.Equal("/v4/loadtracks?identifier=sprec%3Amix%3Atrack%3A123", path);
            var tracks = new[] { new { encoded = "a" }, new { encoded = "a" }, new { encoded = "b" } };
            return new HttpResponseMessage { Content = JsonContent.Create(new { data = new { tracks } }) };
        });

        var lyrics = await Client(app, "mobile-gateway").GetLyricsAsync(42, "abc/+=", default);
        var radio = await Client(app, "playback").RecommendAsync(null, "spotify", "123", default);

        Assert.Equal("one\ntwo", lyrics);
        Assert.Equal(new[] { "a", "b" }, radio);
    }

    [Theory]
    [InlineData(0, 504, "ProviderTimeout")]
    [InlineData(401, 503, "ProviderUnavailable")]
    [InlineData(500, 502, "ProviderFailure")]
    [InlineData(429, 429, "ProviderRateLimited")]
    public async Task ProviderFailureDoesNotRetryOrBreakFavoriteReads(int upstream, int status, string code)
    {
        var calls = 0;
        await using var app = await StartAsync(_ =>
        {
            calls++;
            return upstream == 0 ? throw new TaskCanceledException() : new HttpResponseMessage((HttpStatusCode)upstream);
        });
        var client = Client(app, "playback");

        var error = await Assert.ThrowsAsync<DiscoveryUnavailableException>(() => client.GetLyricsAsync(42, "track", default));

        Assert.Equal(status, error.StatusCode);
        Assert.Equal(code, error.Code);
        Assert.Empty((await client.ListAsync(42, 1, true, default)).Items);
        Assert.Equal(1, calls);
    }

    private static TrackDiscoveryClient Client(WebApplication app, string caller)
    {
        var settings = InternalClientSettings.Read(app.Configuration, caller, "discovery", caller);
        return new TrackDiscoveryClient(app.Services.GetRequiredService<IHttpClientFactory>(), settings);
    }

    private static async Task<WebApplication> StartAsync(Func<HttpRequestMessage, HttpResponseMessage>? send = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["InternalAuth:Enabled"] = "true",
            ["InternalAuth:Callers:playback"] = Convert.ToBase64String(PlaybackKey),
            ["InternalAuth:Callers:mobile-gateway"] = Convert.ToBase64String(GatewayKey),
            ["InternalClients:playback:BaseAddress"] = "https://localhost",
            ["InternalClients:playback:Key"] = Convert.ToBase64String(PlaybackKey),
            ["InternalClients:mobile-gateway:BaseAddress"] = "https://localhost",
            ["InternalClients:mobile-gateway:Key"] = Convert.ToBase64String(GatewayKey),
            ["MusicSearch:Password"] = "fixture"
        });
        InternalRequestAuthentication.Register(builder.Services, builder.Configuration);
        builder.Services.AddSearchOptions(builder.Configuration).AddLavalinkReader().AddTrackProviders().AddFavoriteOperations();
        builder.Services.AddSingleton<IFavoriteRepository, TestFavorites>();
        builder.Services.AddHttpClient(nameof(LavalinkSearchClient)).ConfigurePrimaryHttpMessageHandler(() =>
            new StubHttpMessageHandler((request, _) => Task.FromResult(send!(request))));
        WebApplication? app = null;
        builder.Services.AddHttpClient("discovery-content").ConfigurePrimaryHttpMessageHandler(() => app!.GetTestServer().CreateHandler());
        app = builder.Build();
        InternalRequestAuthentication.Map(app);
        app.MapDiscoveryContent();
        await app.StartAsync();
        return app;
    }

    private sealed class TestFavorites : IFavoriteRepository
    {
        private readonly Dictionary<(ulong User, string Key), FavoriteTrackRecord> _rows = [];

        public Task<int> CountAsync(ulong userId, CancellationToken cancellationToken) =>
            Task.FromResult(_rows.Keys.Count(key => key.User == userId));

        public Task<FavoriteTrackRecord> AddAsync(ulong userId, string trackKey, string trackIdentifier, string title,
            string author, CancellationToken cancellationToken)
        {
            _rows.TryAdd((userId, trackKey), new FavoriteTrackRecord(_rows.Count + 1, trackIdentifier, title, author));
            return Task.FromResult(_rows[(userId, trackKey)]);
        }

        public Task<IReadOnlyList<FavoriteTrackRecord>> ListAsync(ulong userId, int page, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<FavoriteTrackRecord>>(_rows.Where(row => row.Key.User == userId).Select(row => row.Value).ToArray());

        public Task<FavoriteTrackRecord?> GetAsync(ulong userId, long id, CancellationToken cancellationToken) =>
            Task.FromResult<FavoriteTrackRecord?>(_rows.SingleOrDefault(row => row.Key.User == userId && row.Value.Id == id).Value);

        public Task<FavoriteTrackRecord?> FindByTrackKeyAsync(ulong userId, string trackKey, CancellationToken cancellationToken) =>
            Task.FromResult(_rows.GetValueOrDefault((userId, trackKey)));

        public Task<bool> RemoveAsync(ulong userId, long id, CancellationToken cancellationToken)
        {
            var row = _rows.SingleOrDefault(item => item.Key.User == userId && item.Value.Id == id);
            return Task.FromResult(row.Value is not null && _rows.Remove(row.Key));
        }
    }
}
