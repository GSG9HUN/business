using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MelodiasMario.Discovery.Contracts.Search;
using MelodiasMario.Discovery.Core.Favorites;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Infrastructure.Search;
using MelodiasMario.MobileGateway.Services.MusicSearch;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static MelodiasMario.InternalHttp.IntegrationTests.MobileGatewayFixture;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class GatewaySearchRoutingTests
{
    [Fact]
    public async Task MobileSearchDelegatesTheAuthorizedActorAndPreservesProviderRetryHints()
    {
        await using var identity = await IdentityOwnerFixture.StartAsync();
        await using var gateway = await StartAsync(RateLimited, identity: identity);
        await using var scope = gateway.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        Assert.Null(services.GetService<IMusicSearchProvider>());
        Assert.Null(services.GetService<IFavoriteRepository>());
        Assert.Null(services.GetService<LavalinkSearchClient>());
        var search = services.GetRequiredService<IMusicSearchService>();
        var denied = await Assert.ThrowsAsync<MelodiasMario.MobileGateway.Clients.Models.MusicSearchException>(
            () => search.GetCapabilitiesAsync(default));
        Assert.Equal(403, denied.StatusCode);

        using var http = Authorized(gateway);
        using var response = await http.GetAsync("/api/guilds/123/music-search?provider=sptfy&kind=track&query=test");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal(TimeSpan.FromSeconds(17), response.Headers.RetryAfter?.Delta);
        Assert.True(response.Headers.CacheControl!.NoStore);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ProviderRateLimited", body.GetProperty("errorCode").GetString());
    }

    private static HttpResponseMessage RateLimited(HttpRequestMessage request)
    {
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/internal/v1/guilds/123/music-search", request.RequestUri!.PathAndQuery);
        var query = request.Content!.ReadFromJsonAsync<SearchRequest>().GetAwaiter().GetResult();
        Assert.Equal(new SearchRequest("sptfy", "track", "test", null), query);
        var token = new JwtSecurityTokenHandler().ReadJwtToken(request.Headers.Authorization!.Parameter);
        Assert.Equal("mobile-gateway", token.Issuer);
        Assert.Equal("discovery", Assert.Single(token.Audiences));
        Assert.Equal("42", token.Payload["actor_id"]);
        Assert.Equal("123", token.Payload["guild_id"]);
        var response = Reply(new MusicSearchErrorResponse("ProviderRateLimited", "Retry later."), HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(17));
        return response;
    }
}
