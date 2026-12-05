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
        var stateStore = new Mock<IOAuthStateStore>(MockBehavior.Strict);
        var oauth = new Mock<IDiscordOAuthProvider>(MockBehavior.Strict);
        var users = new Mock<ILoginUserRepository>(MockBehavior.Strict);
        var tickets = new Mock<IAuthTicketStore>(MockBehavior.Strict);

        stateStore.Setup(store => store.Consume("invalid")).Returns(false);

        var useCase = new CompleteDiscordLoginUseCase(
            stateStore.Object,
            oauth.Object,
            users.Object,
            tickets.Object);

        var ticket = await useCase.ExecuteAsync("code", "invalid", CancellationToken.None);

        Assert.Null(ticket);
        oauth.VerifyNoOtherCalls();
        users.VerifyNoOtherCalls();
        tickets.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_ValidIdentity_SynchronizesBeforeIssuingTicket()
    {
        var stateStore = new Mock<IOAuthStateStore>(MockBehavior.Strict);
        var oauth = new Mock<IDiscordOAuthProvider>(MockBehavior.Strict);
        var users = new Mock<ILoginUserRepository>(MockBehavior.Strict);
        var tickets = new Mock<IAuthTicketStore>(MockBehavior.Strict);

        var identity = new DiscordLoginIdentity(
            new DiscordLoginUser(42, "fixture", null, null),
            new[] { new DiscordLoginGuild(123, "fixture", null, 8, false) });

        var sequence = new MockSequence();

        stateStore.InSequence(sequence).Setup(store => store.Consume("state")).Returns(true);
        oauth.InSequence(sequence)
            .Setup(provider => provider.GetIdentityAsync("code", CancellationToken.None))
            .ReturnsAsync(identity);
        users.InSequence(sequence)
            .Setup(repository => repository.SynchronizeAsync(identity, CancellationToken.None))
            .Returns(Task.CompletedTask);
        tickets.InSequence(sequence).Setup(store => store.Create(42)).Returns("ticket");

        var useCase = new CompleteDiscordLoginUseCase(
            stateStore.Object,
            oauth.Object,
            users.Object,
            tickets.Object);

        var ticket = await useCase.ExecuteAsync("code", "state", CancellationToken.None);

        Assert.Equal("ticket", ticket);
        users.Verify(repository => repository.SynchronizeAsync(identity, CancellationToken.None), Times.Once);
        tickets.Verify(store => store.Create(42), Times.Once);
    }
}
