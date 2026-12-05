using MelodiasMario.Identity.Core.Users;
using MelodiasMario.Identity.Core.Users.Models;
using MelodiasMario.Identity.Core.Users.UseCases;
using Moq;
using Xunit;

namespace MelodiasMario.Identity.Tests.Users;

public sealed class GetCurrentUserUseCaseTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExecuteAsync_ReadsOnlyRequestedUser(bool exists)
    {
        var repository = new Mock<IUserRepository>(MockBehavior.Strict);
        var now = DateTimeOffset.UtcNow;
        var user = exists ? new UserProfile(42, "fixture", null, null, now, now) : null;

        repository.Setup(item => item.GetUserAsync(42, CancellationToken.None))
            .ReturnsAsync(user);

        var useCase = new GetCurrentUserUseCase(repository.Object);

        var result = await useCase.ExecuteAsync(42, CancellationToken.None);

        Assert.Equal(user, result);
        repository.Verify(item => item.GetUserAsync(42, CancellationToken.None), Times.Once);
    }
}
