using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Authentication.Models;
using MelodiasMario.Identity.Core.Authentication.UseCases;
using Moq;
using Xunit;

namespace MelodiasMario.Identity.Tests.Authentication;

public sealed class LogoutUseCaseTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExecuteAsync_RevokesOnlyExistingSession(bool exists)
    {
        var tokenService = new Mock<ITokenService>(MockBehavior.Strict);
        var authSessionRepository = new Mock<IAuthSessionRepository>(MockBehavior.Strict);
        var sessionId = Guid.NewGuid();

        var storedSession = exists
            ? new StoredAuthSession(sessionId, 42, DateTimeOffset.UtcNow.AddDays(1), null)
            : null;

        tokenService.Setup(service => service.HashRefreshToken("refresh")).Returns("hash");
        authSessionRepository.Setup(repository => repository.GetByRefreshTokenHashAsync("hash", CancellationToken.None))
            .ReturnsAsync(storedSession);

        if (exists)
        {
            authSessionRepository.Setup(repository => repository.RevokeAsync(sessionId, CancellationToken.None))
                .Returns(Task.CompletedTask);
        }

        var logoutUseCase = new LogoutUseCase(tokenService.Object, authSessionRepository.Object);

        await logoutUseCase.ExecuteAsync("refresh", CancellationToken.None);

        authSessionRepository.Verify(
            repository => repository.RevokeAsync(sessionId, CancellationToken.None),
            exists ? Times.Once() : Times.Never());
    }
}
