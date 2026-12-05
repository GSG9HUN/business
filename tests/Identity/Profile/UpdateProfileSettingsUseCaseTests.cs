using MelodiasMario.Identity.Core.Profile;
using MelodiasMario.Identity.Core.Profile.Models;
using MelodiasMario.Identity.Core.Profile.UseCases;
using Moq;
using Xunit;

namespace MelodiasMario.Identity.Tests.Profile;

public sealed class UpdateProfileSettingsUseCaseTests
{
    [Theory]
    [InlineData("invalid", "invalid", ProfileSettingsUpdateStatus.InvalidTheme)]
    [InlineData("en", "", ProfileSettingsUpdateStatus.InvalidTheme)]
    [InlineData("en", "   ", ProfileSettingsUpdateStatus.InvalidTheme)]
    [InlineData("invalid", "dark", ProfileSettingsUpdateStatus.InvalidLanguage)]
    [InlineData("", null, ProfileSettingsUpdateStatus.InvalidLanguage)]
    [InlineData("   ", null, ProfileSettingsUpdateStatus.InvalidLanguage)]
    public async Task ExecuteAsync_InvalidPatch_DoesNotPersist(
        string? language,
        string? theme,
        ProfileSettingsUpdateStatus expected)
    {
        var profileSettingsRepository = new Mock<IProfileSettingsRepository>(MockBehavior.Strict);
        var updateProfileSettingsUseCase = new UpdateProfileSettingsUseCase(profileSettingsRepository.Object);
        var patch = new ProfileSettingsPatch(language, theme, null, null, null);

        var result = await updateProfileSettingsUseCase.ExecuteAsync(42, patch, CancellationToken.None);

        Assert.Equal(expected, result.Status);
        Assert.Null(result.Settings);
        profileSettingsRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_NormalizesValuesAndPreservesOmittedFields()
    {
        var profileSettingsRepository = new Mock<IProfileSettingsRepository>(MockBehavior.Strict);
        var requested = new ProfileSettingsPatch(" HU ", " DARK ", null, false, null);
        var normalized = new ProfileSettingsPatch("hu", "dark", null, false, null);
        var saved = new ProfileSettings(42, "hu", "dark", true, false, true, DateTimeOffset.UtcNow);

        profileSettingsRepository.Setup(item => item.PatchAsync(42, normalized, CancellationToken.None))
            .ReturnsAsync(saved);

        var updateProfileSettingsUseCase = new UpdateProfileSettingsUseCase(profileSettingsRepository.Object);

        var result = await updateProfileSettingsUseCase.ExecuteAsync(42, requested, CancellationToken.None);

        Assert.Equal(ProfileSettingsUpdateStatus.Success, result.Status);
        Assert.Equal(saved, result.Settings);
        profileSettingsRepository.Verify(item => item.PatchAsync(42, normalized, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_EmptyPatch_UsesExistingRepositoryDefaultBehavior()
    {
        var profileSettingsRepository = new Mock<IProfileSettingsRepository>(MockBehavior.Strict);
        var patch = new ProfileSettingsPatch(null, null, null, null, null);
        var saved = new ProfileSettings(42, "en", "system", true, true, false, DateTimeOffset.UtcNow);

        profileSettingsRepository.Setup(item => item.PatchAsync(42, patch, CancellationToken.None))
            .ReturnsAsync(saved);

        var updateProfileSettingsUseCase = new UpdateProfileSettingsUseCase(profileSettingsRepository.Object);

        var result = await updateProfileSettingsUseCase.ExecuteAsync(42, patch, CancellationToken.None);

        Assert.Equal(ProfileSettingsUpdateStatus.Success, result.Status);
        Assert.Equal(saved, result.Settings);
        profileSettingsRepository.Verify(item => item.PatchAsync(42, patch, CancellationToken.None), Times.Once);
    }
}
