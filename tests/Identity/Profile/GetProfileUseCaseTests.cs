using MelodiasMario.Identity.Core.Profile;
using MelodiasMario.Identity.Core.Profile.Models;
using MelodiasMario.Identity.Core.Profile.UseCases;
using MelodiasMario.Identity.Core.Users;
using MelodiasMario.Identity.Core.Users.Models;
using Moq;
using Xunit;

namespace MelodiasMario.Identity.Tests.Profile;

public sealed class GetProfileUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_MissingUser_DoesNotCreateSettings()
    {
        var users = new Mock<IUserRepository>(MockBehavior.Strict);
        var settings = new Mock<IProfileSettingsRepository>(MockBehavior.Strict);

        users.Setup(item => item.GetUserAsync(42, CancellationToken.None))
            .ReturnsAsync((UserProfile?)null);

        var useCase = new GetProfileUseCase(users.Object, settings.Object);

        var result = await useCase.ExecuteAsync(42, CancellationToken.None);

        Assert.Null(result);
        settings.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_ExistingUser_ReturnsIdentityAndStoredSettings()
    {
        var users = new Mock<IUserRepository>(MockBehavior.Strict);
        var settings = new Mock<IProfileSettingsRepository>(MockBehavior.Strict);
        var now = DateTimeOffset.UtcNow;
        var user = new UserProfile(42, "fixture", null, null, now, now);
        var preferences = new ProfileSettings(42, "en", "system", true, true, false, now);
        var sequence = new MockSequence();

        users.InSequence(sequence)
            .Setup(item => item.GetUserAsync(42, CancellationToken.None))
            .ReturnsAsync(user);
        settings.InSequence(sequence)
            .Setup(item => item.GetOrCreateAsync(42, CancellationToken.None))
            .ReturnsAsync(preferences);

        var useCase = new GetProfileUseCase(users.Object, settings.Object);

        var result = await useCase.ExecuteAsync(42, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(user, result.User);
        Assert.Equal(preferences, result.Settings);
    }
}
