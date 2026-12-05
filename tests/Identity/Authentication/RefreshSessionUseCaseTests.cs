using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Authentication.Models;
using MelodiasMario.Identity.Core.Authentication.UseCases;
using Moq;
using Xunit;

namespace MelodiasMario.Identity.Tests.Authentication;

public sealed class RefreshSessionUseCaseTests
{
    [Theory]
    [InlineData("missing")]
    [InlineData("expired")]
    [InlineData("revoked")]
    public async Task ExecuteAsync_InactiveSession_DoesNotRotateOrIssueToken(string scenario)
    {
        var tokenService = new Mock<ITokenService>(MockBehavior.Strict);
        var authSessionRepository = new Mock<IAuthSessionRepository>(MockBehavior.Strict);
        var now = DateTimeOffset.UtcNow;

        StoredAuthSession? storedSession = scenario switch
        {
            "missing" => null,
            "expired" => new StoredAuthSession(Guid.NewGuid(), 42, now.AddMinutes(-1), null),
            "revoked" => new StoredAuthSession(Guid.NewGuid(), 42, now.AddDays(1), now),
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };

        tokenService.Setup(service => service.HashRefreshToken("refresh")).Returns("old-hash");
        authSessionRepository.Setup(repository => repository.GetByRefreshTokenHashAsync("old-hash", CancellationToken.None))
            .ReturnsAsync(storedSession);

        var refreshSessionUseCase = new RefreshSessionUseCase(tokenService.Object, authSessionRepository.Object);

        var result = await refreshSessionUseCase.ExecuteAsync("refresh", CancellationToken.None);

        Assert.Null(result);
        tokenService.Verify(service => service.HashRefreshToken("refresh"), Times.Once);
        authSessionRepository.Verify(repository => repository.GetByRefreshTokenHashAsync("old-hash", CancellationToken.None), Times.Once);
        tokenService.VerifyNoOtherCalls();
        authSessionRepository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExecuteAsync_IssuesTokensOnlyAfterSuccessfulConditionalRotation(bool rotationSucceeds)
    {
        var tokenService = new Mock<ITokenService>(MockBehavior.Strict);
        var authSessionRepository = new Mock<IAuthSessionRepository>(MockBehavior.Strict);
        var storedSession = new StoredAuthSession(Guid.NewGuid(), 42, DateTimeOffset.UtcNow.AddDays(1), null);
        var sequence = new MockSequence();

        tokenService.InSequence(sequence).Setup(service => service.HashRefreshToken("refresh")).Returns("old-hash");
        authSessionRepository.InSequence(sequence)
            .Setup(repository => repository.GetByRefreshTokenHashAsync("old-hash", CancellationToken.None))
            .ReturnsAsync(storedSession);
        tokenService.InSequence(sequence).Setup(service => service.CreateRefreshToken()).Returns("new-refresh");
        tokenService.InSequence(sequence).Setup(service => service.HashRefreshToken("new-refresh")).Returns("new-hash");
        authSessionRepository.InSequence(sequence)
            .Setup(repository => repository.RotateRefreshTokenAsync(
                storedSession.SessionId,
                "old-hash",
                "new-hash",
                It.IsAny<DateTimeOffset>(),
                CancellationToken.None))
            .ReturnsAsync(rotationSucceeds);

        if (rotationSucceeds)
        {
            tokenService.InSequence(sequence)
                .Setup(service => service.CreateAccessToken(storedSession.SessionId, storedSession.DiscordUserId))
                .Returns("access");
        }

        var refreshSessionUseCase = new RefreshSessionUseCase(tokenService.Object, authSessionRepository.Object);

        var result = await refreshSessionUseCase.ExecuteAsync("refresh", CancellationToken.None);

        if (rotationSucceeds)
        {
            Assert.NotNull(result);
            Assert.Equal("access", result.AccessToken);
            Assert.Equal("new-refresh", result.RefreshToken);
            Assert.Equal(900, result.ExpiresInSeconds);
        }
        else
        {
            Assert.Null(result);
        }

        authSessionRepository.Verify(repository => repository.RotateRefreshTokenAsync(
            storedSession.SessionId,
            "old-hash",
            "new-hash",
            It.IsAny<DateTimeOffset>(),
            CancellationToken.None), Times.Once);

        tokenService.Verify(
            service => service.CreateAccessToken(storedSession.SessionId, storedSession.DiscordUserId),
            rotationSucceeds ? Times.Once() : Times.Never());
    }
}
