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
        var authTicketStore = new Mock<IAuthTicketStore>(MockBehavior.Strict);
        var tokenService = new Mock<ITokenService>(MockBehavior.Strict);
        var authSessionRepository = new Mock<IAuthSessionRepository>(MockBehavior.Strict);
        ulong userId = 0;

        authTicketStore.Setup(store => store.Consume("invalid", out userId)).Returns(false);

        var exchangeAuthTicketUseCase = new ExchangeAuthTicketUseCase(authTicketStore.Object, tokenService.Object, authSessionRepository.Object);

        var session = await exchangeAuthTicketUseCase.ExecuteAsync("invalid", CancellationToken.None);

        Assert.Null(session);
        authSessionRepository.VerifyNoOtherCalls();
        tokenService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_ValidTicket_PersistsHashBeforeIssuingAccessToken()
    {
        var authTicketStore = new Mock<IAuthTicketStore>(MockBehavior.Strict);
        var tokenService = new Mock<ITokenService>(MockBehavior.Strict);
        var authSessionRepository = new Mock<IAuthSessionRepository>(MockBehavior.Strict);

        ulong userId = 42;
        var now = DateTimeOffset.UtcNow;
        Guid createdSessionId = Guid.Empty;

        authTicketStore.Setup(store => store.Consume("ticket", out userId)).Returns(true);

        var sequence = new MockSequence();

        tokenService.InSequence(sequence).Setup(service => service.CreateRefreshToken()).Returns("refresh");
        tokenService.InSequence(sequence).Setup(service => service.HashRefreshToken("refresh")).Returns("hash");
        authSessionRepository.InSequence(sequence)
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
        tokenService.InSequence(sequence)
            .Setup(service => service.CreateAccessToken(It.IsAny<Guid>(), userId))
            .Returns("access");

        var exchangeAuthTicketUseCase = new ExchangeAuthTicketUseCase(authTicketStore.Object, tokenService.Object, authSessionRepository.Object);

        var session = await exchangeAuthTicketUseCase.ExecuteAsync("ticket", CancellationToken.None);

        Assert.NotNull(session);
        Assert.NotEqual(Guid.Empty, createdSessionId);
        Assert.Equal("access", session.AccessToken);
        Assert.Equal("refresh", session.RefreshToken);
        Assert.Equal(AuthSession.AccessTokenLifetimeSeconds, session.ExpiresInSeconds);
        Assert.InRange(
            session.ExpiresAtMillis,
            now.AddSeconds(900).ToUnixTimeMilliseconds(),
            DateTimeOffset.UtcNow.AddSeconds(900).ToUnixTimeMilliseconds());

        tokenService.Verify(service => service.CreateAccessToken(createdSessionId, userId), Times.Once);
    }
}
