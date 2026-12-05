using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Authentication.Models;
using MelodiasMario.Identity.Core.Authentication.UseCases;
using Moq;
using Xunit;

namespace MelodiasMario.Identity.Tests.Authentication;

public sealed class CompleteDiscordLoginUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_InvalidState_DoesNotContactDiscordOrIssueTicket()
    {
        var oauthStateStore = new Mock<IOAuthStateStore>(MockBehavior.Strict);
        var discordOAuthProvider = new Mock<IDiscordOAuthProvider>(MockBehavior.Strict);
        var loginUserRepository = new Mock<ILoginUserRepository>(MockBehavior.Strict);
        var authTicketStore = new Mock<IAuthTicketStore>(MockBehavior.Strict);

        oauthStateStore.Setup(store => store.Consume("invalid")).Returns(false);

        var completeDiscordLoginUseCase = new CompleteDiscordLoginUseCase(
            oauthStateStore.Object,
            discordOAuthProvider.Object,
            loginUserRepository.Object,
            authTicketStore.Object);

        var ticket = await completeDiscordLoginUseCase.ExecuteAsync("code", "invalid", CancellationToken.None);

        Assert.Null(ticket);
        discordOAuthProvider.VerifyNoOtherCalls();
        loginUserRepository.VerifyNoOtherCalls();
        authTicketStore.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_ValidIdentity_SynchronizesBeforeIssuingTicket()
    {
        var oauthStateStore = new Mock<IOAuthStateStore>(MockBehavior.Strict);
        var discordOAuthProvider = new Mock<IDiscordOAuthProvider>(MockBehavior.Strict);
        var loginUserRepository = new Mock<ILoginUserRepository>(MockBehavior.Strict);
        var authTicketStore = new Mock<IAuthTicketStore>(MockBehavior.Strict);

        var identity = new DiscordLoginIdentity(
            new DiscordLoginUser(42, "fixture", null, null),
            new[] { new DiscordLoginGuild(123, "fixture", null, 8, false) });

        var sequence = new MockSequence();

        oauthStateStore.InSequence(sequence).Setup(store => store.Consume("state")).Returns(true);
        discordOAuthProvider.InSequence(sequence)
            .Setup(provider => provider.GetIdentityAsync("code", CancellationToken.None))
            .ReturnsAsync(identity);
        loginUserRepository.InSequence(sequence)
            .Setup(repository => repository.SynchronizeAsync(identity, CancellationToken.None))
            .Returns(Task.CompletedTask);
        authTicketStore.InSequence(sequence).Setup(store => store.Create(42)).Returns("ticket");

        var completeDiscordLoginUseCase = new CompleteDiscordLoginUseCase(
            oauthStateStore.Object,
            discordOAuthProvider.Object,
            loginUserRepository.Object,
            authTicketStore.Object);

        var ticket = await completeDiscordLoginUseCase.ExecuteAsync("code", "state", CancellationToken.None);

        Assert.Equal("ticket", ticket);
        loginUserRepository.Verify(repository => repository.SynchronizeAsync(identity, CancellationToken.None), Times.Once);
        authTicketStore.Verify(store => store.Create(42), Times.Once);
    }
}
