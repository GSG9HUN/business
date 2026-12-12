using System.Security.Claims;
using System.Text.Json;
using API.Handlers.Discovery;
using DC_bot.Interface.Service.Persistence.MobileApps;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace DC_bot_tests.UnitTests.API;

[Trait("Category", "Unit")]
public sealed class DiscoveryHandlerTests
{
    private readonly Mock<ICurrentTrackReader> _currentTrackReader = new(MockBehavior.Strict);
    private readonly Mock<IDiscoveryClient> _discoveryClient = new(MockBehavior.Strict);

    [Fact]
    public async Task DeniedGuildNeverLoadsPlaybackOrFavorites()
    {
        var result = await ReadAsync("current", GuildAccessStatus.PremiumRequired);

        Assert.Equal(403, ((IStatusCodeHttpResult)result).StatusCode);
        _currentTrackReader.VerifyNoOtherCalls();
        _discoveryClient.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("lyrics")]
    [InlineData("recommendations")]
    public async Task MissingSourceReturnsEmptyViewWithoutProvider(string kind)
    {
        _currentTrackReader.Setup(reader => reader.CaptureAsync(123, default)).ReturnsAsync((TrackSeed?)null);

        var result = await ReadAsync(kind);

        Assert.Equal(200, ((IStatusCodeHttpResult)result).StatusCode);
        var payload = JsonSerializer.SerializeToElement(((IValueHttpResult)result).Value);
        Assert.Equal(0, payload.GetProperty("Tracks").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, payload.GetProperty("Text").ValueKind);
        _discoveryClient.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PublicFavoritesKeepStringIdsAndHideEncodedSources()
    {
        var item = new SavedFavorite(7, "private-encoded-source", "Title", "Artist");
        _discoveryClient.Setup(client => client.ListAsync(42, 1, false, default)).ReturnsAsync(new FavoritePage([item], 11, 1));

        var result = await ReadAsync("favorites");

        var payload = JsonSerializer.SerializeToElement(((IValueHttpResult)result).Value);
        Assert.Equal("7", payload.GetProperty("Tracks")[0].GetProperty("Id").GetString());
        Assert.True(payload.GetProperty("HasMore").GetBoolean());
        Assert.DoesNotContain(item.TrackIdentifier, payload.GetRawText());
        _currentTrackReader.VerifyNoOtherCalls();
    }

    private async Task<IResult> ReadAsync(string kind, GuildAccessStatus access = GuildAccessStatus.Allowed)
    {
        var checkAccess = new Mock<ICheckGuildAccessUseCase>(MockBehavior.Strict);
        checkAccess.Setup(check => check.ExecuteAsync(42, 123, default)).ReturnsAsync(access);
        await using var services = new ServiceCollection().AddSingleton(checkAccess.Object).BuildServiceProvider();
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "42")])),
            RequestServices = services
        };
        context.Items["guildId"] = 123UL;

        return await DiscoveryHandlers.ReadAsync(context, kind, Mock.Of<IMobileAppUserRepository>(), _discoveryClient.Object,
            _currentTrackReader.Object, default);
    }
}
