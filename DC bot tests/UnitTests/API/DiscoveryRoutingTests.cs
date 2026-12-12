using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using API.Services.MusicSearch;
using DC_bot.Repositories.Discovery;
using DC_bot.Startup.DependencyInjection;
using MelodiasMario.Discovery.Contracts.Search;
using MelodiasMario.Discovery.Core.Favorites;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Infrastructure.Search;
using MelodiasMario.Playback.Core.Discovery;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using MelodiasMario.Playback.Infrastructure.Clients;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DC_bot_tests.UnitTests.API;

[Trait("Category", "Unit")]
public sealed class DiscoveryRoutingTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RemoteContentHasNoLegacyFavoriteWriter(bool mobileApi)
    {
        var configuration = RemoteConfiguration();
        configuration["DiscoveryContent:RemoteEnabled"] = "true";
        var services = new ServiceCollection().AddMusicSearch(configuration).AddDiscoveryContent(configuration, mobileApi);
        using var provider = services.BuildServiceProvider();

        Assert.IsType<TrackDiscoveryClient>(provider.GetRequiredService<IDiscoveryClient>());
        Assert.Null(provider.GetService<IFavoriteRepository>());
        Assert.Null(provider.GetService<LavalinkSearchClient>());
    }

    [Fact]
    public void RemotePickerDoesNotRegisterLegacyStorage()
    {
        var services = new ServiceCollection().AddSearchPicker(RemoteConfiguration());
        using var provider = services.BuildServiceProvider();

        Assert.IsType<DiscoveryServiceClient>(provider.GetRequiredService<ISearchPickerClient>());
        Assert.Null(provider.GetService<ISearchSettingsRepository>());
    }

    [Fact]
    public async Task DefaultSearchStaysLocalWithoutDiscoveryCredentials()
    {
        var services = new ServiceCollection().AddMusicSearch(new ConfigurationBuilder().Build());
        await using var provider = services.BuildServiceProvider();
        var search = provider.GetRequiredService<IMusicSearchService>();

        Assert.All(await search.GetCapabilitiesAsync(default), capability => Assert.False(capability.SupportsTrackSearch));
        Assert.IsType<LavalinkMusicSearchProvider>(provider.GetRequiredService<IMusicSearchProvider>());
    }

    [Fact]
    public async Task RemoteSearchDelegatesGuildAndUserAndPreservesRetryHint()
    {
        var services = new ServiceCollection().AddMusicSearch(RemoteConfiguration());
        services.AddHttpClient("discovery-search").ConfigurePrimaryHttpMessageHandler(() => new SearchHandler());
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var search = scope.ServiceProvider.GetRequiredService<IMusicSearchService>();
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "42")])) };
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = context;

        var denied = await Assert.ThrowsAsync<MusicSearchException>(() => search.GetCapabilitiesAsync(default));
        Assert.Equal(403, denied.StatusCode);
        context.Items["guildId"] = 123UL;
        var error = await Assert.ThrowsAsync<MusicSearchException>(() =>
            search.SearchAsync("sptfy", "track", "test", null, default));

        Assert.Equal(429, error.StatusCode);
        Assert.Equal("ProviderRateLimited", error.Code);
        Assert.Equal(17, error.RetryAfterSeconds);
        Assert.Null(provider.GetService<IMusicSearchProvider>());
        Assert.NotNull(provider.GetService<LavalinkSearchClient>());
    }

    private static IConfiguration RemoteConfiguration() =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["DiscoverySearch:RemoteEnabled"] = "true",
            ["DiscoveryPicker:RemoteEnabled"] = "true",
            ["InternalClients:discovery:BaseAddress"] = "https://discovery.invalid",
            ["InternalClients:discovery:Key"] = Convert.ToBase64String(Enumerable.Range(1, 32).Select(value => (byte)value).ToArray())
        }).Build();

    private sealed class SearchHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("/internal/v1/guilds/123/music-search", request.RequestUri!.PathAndQuery);
            Assert.Equal("test", (await request.Content!.ReadFromJsonAsync<SearchRequest>(cancellationToken))!.Query);
            var token = new JwtSecurityTokenHandler().ReadJwtToken(request.Headers.Authorization!.Parameter);
            Assert.Equal("mobile-gateway", token.Issuer);
            Assert.Equal("discovery", Assert.Single(token.Audiences));
            Assert.Equal("42", token.Payload["actor_id"]);
            Assert.Equal("123", token.Payload["guild_id"]);

            return new HttpResponseMessage(HttpStatusCode.TooManyRequests)
            {
                Content = JsonContent.Create(new MusicSearchErrorResponse("ProviderRateLimited", "Retry later.")),
                Headers = { RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(17)) }
            };
        }
    }
}
