using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Authentication.UseCases;
using Moq;
using Xunit;

namespace MelodiasMario.Identity.Tests.Authentication;

public sealed class StartDiscordLoginUseCaseTests
{
    [Fact]
    public void Execute_UsesNewStateInAuthorizationUrl()
    {
        var oauthStateStore = new Mock<IOAuthStateStore>(MockBehavior.Strict);
        var discordOAuthProvider = new Mock<IDiscordOAuthProvider>(MockBehavior.Strict);

        oauthStateStore.Setup(store => store.Create()).Returns("state");
        discordOAuthProvider.Setup(provider => provider.CreateAuthorizeUrl("state")).Returns("https://example.invalid/authorize");

        var startDiscordLoginUseCase = new StartDiscordLoginUseCase(oauthStateStore.Object, discordOAuthProvider.Object);

        var url = startDiscordLoginUseCase.Execute();

        Assert.Equal("https://example.invalid/authorize", url);
        oauthStateStore.Verify(store => store.Create(), Times.Once);
        discordOAuthProvider.Verify(provider => provider.CreateAuthorizeUrl("state"), Times.Once);
    }
}
