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
        var tokens = new Mock<ITokenService>(MockBehavior.Strict);
        var sessions = new Mock<IAuthSessionRepository>(MockBehavior.Strict);
        var sessionId = Guid.NewGuid();

        var storedSession = exists
            ? new StoredAuthSession(sessionId, 42, DateTimeOffset.UtcNow.AddDays(1), null)
            : null;

        tokens.Setup(service => service.HashRefreshToken("refresh")).Returns("hash");
        sessions.Setup(repository => repository.GetByRefreshTokenHashAsync("hash", CancellationToken.None))
            .ReturnsAsync(storedSession);

        if (exists)
        {
            sessions.Setup(repository => repository.RevokeAsync(sessionId, CancellationToken.None))
                .Returns(Task.CompletedTask);
        }

        var useCase = new LogoutUseCase(tokens.Object, sessions.Object);

        await useCase.ExecuteAsync("refresh", CancellationToken.None);

        sessions.Verify(
            repository => repository.RevokeAsync(sessionId, CancellationToken.None),
            exists ? Times.Once() : Times.Never());
    }
}
