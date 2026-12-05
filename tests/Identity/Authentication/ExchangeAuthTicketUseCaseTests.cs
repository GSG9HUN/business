using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Authentication.Models;
using MelodiasMario.Identity.Core.Authentication.UseCases;
using Moq;
using Xunit;

namespace MelodiasMario.Identity.Tests.Authentication;

public sealed class ExchangeAuthTicketUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_InvalidTicket_DoesNotCreateSession()
    {
        var tickets = new Mock<IAuthTicketStore>(MockBehavior.Strict);
        var tokens = new Mock<ITokenService>(MockBehavior.Strict);
        var sessions = new Mock<IAuthSessionRepository>(MockBehavior.Strict);
        ulong userId = 0;

        tickets.Setup(store => store.Consume("invalid", out userId)).Returns(false);

        var useCase = new ExchangeAuthTicketUseCase(tickets.Object, tokens.Object, sessions.Object);

        var session = await useCase.ExecuteAsync("invalid", CancellationToken.None);

        Assert.Null(session);
        sessions.VerifyNoOtherCalls();
        tokens.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_ValidTicket_PersistsHashBeforeIssuingAccessToken()
    {
        var tickets = new Mock<IAuthTicketStore>(MockBehavior.Strict);
        var tokens = new Mock<ITokenService>(MockBehavior.Strict);
        var sessions = new Mock<IAuthSessionRepository>(MockBehavior.Strict);

        ulong userId = 42;
        var now = DateTimeOffset.UtcNow;
        Guid createdSessionId = Guid.Empty;

        tickets.Setup(store => store.Consume("ticket", out userId)).Returns(true);

        var sequence = new MockSequence();

        tokens.InSequence(sequence).Setup(service => service.CreateRefreshToken()).Returns("refresh");
        tokens.InSequence(sequence).Setup(service => service.HashRefreshToken("refresh")).Returns("hash");
        sessions.InSequence(sequence)
            .Setup(repository => repository.CreateAsync(
                It.IsAny<Guid>(),
                userId,
                "hash",
                It.IsAny<DateTimeOffset>(),
                CancellationToken.None))
            .Callback<Guid, ulong, string, DateTimeOffset, CancellationToken>(
                (sessionId, _, _, expiration, _) =>
                {
                    createdSessionId = sessionId;
                    Assert.InRange(expiration, now.AddDays(30), DateTimeOffset.UtcNow.AddDays(30));
                })
            .Returns(Task.CompletedTask);
        tokens.InSequence(sequence)
            .Setup(service => service.CreateAccessToken(It.IsAny<Guid>(), userId))
            .Returns("access");

        var useCase = new ExchangeAuthTicketUseCase(tickets.Object, tokens.Object, sessions.Object);

        var session = await useCase.ExecuteAsync("ticket", CancellationToken.None);

        Assert.NotNull(session);
        Assert.NotEqual(Guid.Empty, createdSessionId);
        Assert.Equal("access", session.AccessToken);
        Assert.Equal("refresh", session.RefreshToken);
        Assert.Equal(AuthSession.AccessTokenLifetimeSeconds, session.ExpiresInSeconds);
        Assert.InRange(
            session.ExpiresAtMillis,
            now.AddSeconds(900).ToUnixTimeMilliseconds(),
            DateTimeOffset.UtcNow.AddSeconds(900).ToUnixTimeMilliseconds());

        tokens.Verify(service => service.CreateAccessToken(createdSessionId, userId), Times.Once);
    }
}
