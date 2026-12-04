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
        var stateStore = new Mock<IOAuthStateStore>(MockBehavior.Strict);
        var oauth = new Mock<IDiscordOAuthProvider>(MockBehavior.Strict);

        stateStore.Setup(store => store.Create()).Returns("state");
        oauth.Setup(provider => provider.CreateAuthorizeUrl("state")).Returns("https://example.invalid/authorize");

        var useCase = new StartDiscordLoginUseCase(stateStore.Object, oauth.Object);

        var url = useCase.Execute();

        Assert.Equal("https://example.invalid/authorize", url);
        stateStore.Verify(store => store.Create(), Times.Once);
        oauth.Verify(provider => provider.CreateAuthorizeUrl("state"), Times.Once);
    }
}
