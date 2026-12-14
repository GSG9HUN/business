using MelodiasMario.Identity.Core.Language;
using MelodiasMario.Identity.Core.Language.UseCases;
using Moq;
using Xunit;

namespace MelodiasMario.Identity.Tests.Language;

public sealed class SetGuildLanguageUseCaseTests
{
    [Theory]
    [InlineData("en", "en")]
    [InlineData(" HU ", "hu")]
    public async Task ExecuteAsync_SupportedLanguage_SavesNormalizedCode(string input, string expected)
    {
        var guildLanguageRepository = new Mock<IGuildLanguageRepository>(MockBehavior.Strict);

        guildLanguageRepository.Setup(item => item.SaveAsync(123, expected, CancellationToken.None)).Returns(Task.CompletedTask);

        var setGuildLanguageUseCase = new SetGuildLanguageUseCase(guildLanguageRepository.Object);

        var result = await setGuildLanguageUseCase.ExecuteAsync(123, input, CancellationToken.None);

        Assert.Equal(expected, result);
        guildLanguageRepository.Verify(item => item.SaveAsync(123, expected, CancellationToken.None), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("de")]
    [InlineData("en-US")]
    public async Task ExecuteAsync_UnsupportedLanguage_DoesNotSave(string input)
    {
        var guildLanguageRepository = new Mock<IGuildLanguageRepository>(MockBehavior.Strict);
        var setGuildLanguageUseCase = new SetGuildLanguageUseCase(guildLanguageRepository.Object);

        var result = await setGuildLanguageUseCase.ExecuteAsync(123, input, CancellationToken.None);

        Assert.Null(result);
        guildLanguageRepository.VerifyNoOtherCalls();
    }
}
