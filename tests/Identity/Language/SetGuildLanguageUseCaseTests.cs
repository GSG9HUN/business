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
    public void Execute_SupportedLanguage_SavesNormalizedCode(string input, string expected)
    {
        var guildLanguageRepository = new Mock<IGuildLanguageRepository>(MockBehavior.Strict);

        guildLanguageRepository.Setup(item => item.SaveLanguage(123, expected));

        var setGuildLanguageUseCase = new SetGuildLanguageUseCase(guildLanguageRepository.Object);

        var result = setGuildLanguageUseCase.Execute(123, input);

        Assert.True(result);
        guildLanguageRepository.Verify(item => item.SaveLanguage(123, expected), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("de")]
    [InlineData("en-US")]
    public void Execute_UnsupportedLanguage_DoesNotSave(string input)
    {
        var guildLanguageRepository = new Mock<IGuildLanguageRepository>(MockBehavior.Strict);
        var setGuildLanguageUseCase = new SetGuildLanguageUseCase(guildLanguageRepository.Object);

        var result = setGuildLanguageUseCase.Execute(123, input);

        Assert.False(result);
        guildLanguageRepository.VerifyNoOtherCalls();
    }
}
