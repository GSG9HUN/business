using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MelodiasMario.Discovery.Contracts.Favorites;
using MelodiasMario.MobileGateway.Clients.Models;
using Xunit;
using static MelodiasMario.InternalHttp.IntegrationTests.MobileGatewayFixture;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class GatewayDiscoveryTests
{
    private const string GuildAccess = "/internal/v1/identity/guilds/access";

    [Fact]
    public async Task DeniedGuildNeverLoadsPlaybackOrFavorites()
    {
        await using var app = await StartAsync(request =>
        {
            Assert.Equal(GuildAccess, request.RequestUri!.AbsolutePath);
            return Reply(new
            {
                value = GuildAccessStatus.PremiumRequired
            });
        });
        using var http = Authorized(app);
        using var response = await http.GetAsync("/api/guilds/123/discovery/current");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True(response.Headers.CacheControl!.NoStore);
    }

    [Theory]
    [InlineData("lyrics")]
    [InlineData("recommendations")]
    public async Task MissingSourceReturnsEmptyViewWithoutProvider(string kind)
    {
        await using var app = await StartAsync(request => request.RequestUri!.AbsolutePath switch
        {
            GuildAccess => Reply(new { value = GuildAccessStatus.Allowed }),
            "/internal/v1/playback/views/read/state/123" => Reply(new { guildId = 123, data = new { guildId = 123 } }),
            _ => throw new InvalidOperationException("Unexpected owner request.")
        });
        using var http = Authorized(app);
        var view = await http.GetFromJsonAsync<JsonElement>("/api/guilds/123/discovery/" + kind);
        Assert.Equal(0, view.GetProperty("tracks").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, view.GetProperty("text").ValueKind);
    }

    [Fact]
    public async Task FavoritesKeepStringIdsAndHideEncodedSources()
    {
        var item = new FavoriteItem(7, "private-encoded-source", "Title", "Artist");
        await using var app = await StartAsync(request => request.RequestUri!.AbsolutePath switch
        {
            GuildAccess => Reply(new { value = GuildAccessStatus.Allowed }),
            "/internal/v1/me/favorites" => Reply(new FavoriteResponse([item], 11, 1, false)),
            "/internal/v1/playback/views/read/tracks" => Reply(new { guildId = 123, data = new object?[] { null } }),
            _ => throw new InvalidOperationException("Unexpected owner request.")
        });
        using var http = Authorized(app);
        var page = await http.GetFromJsonAsync<JsonElement>("/api/guilds/123/discovery/favorites");
        Assert.Equal("7", page.GetProperty("tracks")[0].GetProperty("id").GetString());
        Assert.True(page.GetProperty("hasMore").GetBoolean());
        Assert.DoesNotContain(item.TrackIdentifier, page.GetRawText());
    }
}
