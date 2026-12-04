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
        var tokens = new Mock<ITokenService>(MockBehavior.Strict);
        var sessions = new Mock<IAuthSessionRepository>(MockBehavior.Strict);
        var now = DateTimeOffset.UtcNow;

        StoredAuthSession? storedSession = scenario switch
        {
            "missing" => null,
            "expired" => new StoredAuthSession(Guid.NewGuid(), 42, now.AddMinutes(-1), null),
            "revoked" => new StoredAuthSession(Guid.NewGuid(), 42, now.AddDays(1), now),
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };

        tokens.Setup(service => service.HashRefreshToken("refresh")).Returns("old-hash");
        sessions.Setup(repository => repository.GetByRefreshTokenHashAsync("old-hash", CancellationToken.None))
            .ReturnsAsync(storedSession);

        var useCase = new RefreshSessionUseCase(tokens.Object, sessions.Object);

        var result = await useCase.ExecuteAsync("refresh", CancellationToken.None);

        Assert.Null(result);
        tokens.Verify(service => service.HashRefreshToken("refresh"), Times.Once);
        sessions.Verify(repository => repository.GetByRefreshTokenHashAsync("old-hash", CancellationToken.None), Times.Once);
        tokens.VerifyNoOtherCalls();
        sessions.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExecuteAsync_IssuesTokensOnlyAfterSuccessfulConditionalRotation(bool rotationSucceeds)
    {
        var tokens = new Mock<ITokenService>(MockBehavior.Strict);
        var sessions = new Mock<IAuthSessionRepository>(MockBehavior.Strict);
        var storedSession = new StoredAuthSession(Guid.NewGuid(), 42, DateTimeOffset.UtcNow.AddDays(1), null);
        var sequence = new MockSequence();

        tokens.InSequence(sequence).Setup(service => service.HashRefreshToken("refresh")).Returns("old-hash");
        sessions.InSequence(sequence)
            .Setup(repository => repository.GetByRefreshTokenHashAsync("old-hash", CancellationToken.None))
            .ReturnsAsync(storedSession);
        tokens.InSequence(sequence).Setup(service => service.CreateRefreshToken()).Returns("new-refresh");
        tokens.InSequence(sequence).Setup(service => service.HashRefreshToken("new-refresh")).Returns("new-hash");
        sessions.InSequence(sequence)
            .Setup(repository => repository.RotateRefreshTokenAsync(
                storedSession.SessionId,
                "old-hash",
                "new-hash",
                It.IsAny<DateTimeOffset>(),
                CancellationToken.None))
            .ReturnsAsync(rotationSucceeds);

        if (rotationSucceeds)
        {
            tokens.InSequence(sequence)
                .Setup(service => service.CreateAccessToken(storedSession.SessionId, storedSession.DiscordUserId))
                .Returns("access");
        }

        var useCase = new RefreshSessionUseCase(tokens.Object, sessions.Object);

        var result = await useCase.ExecuteAsync("refresh", CancellationToken.None);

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

        sessions.Verify(repository => repository.RotateRefreshTokenAsync(
            storedSession.SessionId,
            "old-hash",
            "new-hash",
            It.IsAny<DateTimeOffset>(),
            CancellationToken.None), Times.Once);

        tokens.Verify(
            service => service.CreateAccessToken(storedSession.SessionId, storedSession.DiscordUserId),
            rotationSucceeds ? Times.Once() : Times.Never());
    }
}
