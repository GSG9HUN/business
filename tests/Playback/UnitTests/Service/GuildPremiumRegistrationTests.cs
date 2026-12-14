using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using DC_bot.Configuration;
using DC_bot.Startup.DependencyInjection;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Infrastructure.Clients;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace DC_bot_tests.UnitTests.Service;

[Trait("Category", "Unit")]
public sealed class GuildPremiumRegistrationTests
{
    [Fact]
    public async Task LegacyModeChecksOnlyTheLocalGuild()
    {
        var guildRepository = new Mock<IGuildRepository>(MockBehavior.Strict);
        guildRepository.Setup(repository => repository.IsPremiumAsync(123, default)).ReturnsAsync(true);
        var services = new ServiceCollection().AddSingleton(guildRepository.Object);
        services.AddCoreBotServices(new BotSettings(), new ConfigurationBuilder().Build());
        using var provider = services.BuildServiceProvider();
        var premiumAccess = Assert.Single(provider.GetServices<IGuildPremiumAccess>());

        Assert.True(await premiumAccess.IsPremiumAsync(123, 42, default));
        guildRepository.Verify(repository => repository.IsPremiumAsync(123, default), Times.Once);
    }

    [Fact]
    public async Task OwnerModeDelegatesActorAndGuildWithoutResolvingLegacyStorage()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["IdentityOwner:Enabled"] = "true",
            ["InternalClients:identity:BaseAddress"] = "https://identity.invalid",
            ["InternalClients:identity:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
        }).Build();
        var services = new ServiceCollection().AddCoreBotServices(new BotSettings(), configuration);
        services.AddHttpClient(IdentityClientRegistration.ClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new PremiumResponseHandler());
        using var provider = services.BuildServiceProvider();
        var premiumAccess = Assert.Single(provider.GetServices<IGuildPremiumAccess>());

        Assert.True(await premiumAccess.IsPremiumAsync(123, 42, default));
        Assert.False(await premiumAccess.IsPremiumAsync(123, 42, default));
        await Assert.ThrowsAsync<HttpRequestException>(() => premiumAccess.IsPremiumAsync(123, 42, default));
    }

    [Fact]
    public void MissingOwnerCredentialsStopRegistration()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["IdentityOwner:Enabled"] = "true",
            ["InternalClients:identity:BaseAddress"] = "https://identity.invalid"
        }).Build();

        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddCoreBotServices(new BotSettings(), configuration));
    }

    private sealed class PremiumResponseHandler : HttpMessageHandler
    {
        private int _calls;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("https://identity.invalid/internal/v1/identity/playback/123/premium", request.RequestUri!.AbsoluteUri);
            Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
            var token = new JwtSecurityTokenHandler().ReadJwtToken(request.Headers.Authorization.Parameter);
            Assert.Equal("playback", token.Issuer);
            Assert.Equal("identity", Assert.Single(token.Audiences));
            Assert.Equal("42", token.Payload["actor_id"]);
            Assert.Equal("123", token.Payload["guild_id"]);
            _calls++;
            return Task.FromResult(new HttpResponseMessage(_calls > 2 ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new IdentityReply<bool>(_calls == 1))
            });
        }
    }
}
