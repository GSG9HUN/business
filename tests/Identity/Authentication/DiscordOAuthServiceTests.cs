using MelodiasMario.Identity.Infrastructure.Authentication;
using MelodiasMario.Identity.Infrastructure.Authentication.Discord;
using Microsoft.Extensions.Options;
using Xunit;

namespace MelodiasMario.Identity.Tests.Authentication;

public sealed class DiscordOAuthServiceTests
{
    [Fact]
    public async Task GetIdentityAsync_MapsDiscordSnowflakesAndStringPermissions()
    {
        using var discordOAuthTestHandler = new DiscordOAuthTestHandler();
        using var httpClient = new HttpClient(discordOAuthTestHandler);

        var discordOAuthOptions = Options.Create(new DiscordOAuthOptions
        {
            ClientId = "fixture-id",
            ClientSecret = "fixture-secret",
            RedirectUri = "https://example.invalid/callback"
        });

        var discordOAuthService = new DiscordOAuthService(httpClient, discordOAuthOptions);

        var identity = await discordOAuthService.GetIdentityAsync("fixture-code", CancellationToken.None);

        Assert.Equal(18446744073709551615UL, identity.User.DiscordUserId);
        Assert.Equal("fixture-user", identity.User.Username);

        var guild = Assert.Single(identity.Guilds);

        Assert.Equal(123UL, guild.GuildId);
        Assert.Equal(8UL, guild.Permissions);
        Assert.True(guild.IsOwner);
        Assert.Equal(3, discordOAuthTestHandler.RequestCount);
    }
}
