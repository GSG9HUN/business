using DC_bot.Interface.Service.IO;
using DC_bot.Service;
using DC_bot.Service.Localization;
using MelodiasMario.Identity.Core.Language.UseCases;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DC_bot_tests.UnitTests.Service;

[Trait("Category", "Unit")]
public sealed class GuildLanguageLocalizationTests
{
    [Fact]
    public void Get_MissingGuildPreference_LoadsEnglishDictionary()
    {
        var directory = Directory.GetCurrentDirectory();
        var preferencePath = Path.Combine(directory, "guildFiles/localization", "123.json");
        var translationPath = Path.Combine(directory, "localization", "en.json");
        var fileSystem = new Mock<IFileSystem>(MockBehavior.Strict);

        fileSystem.Setup(item => item.DirectoryExists(Path.Combine(directory, "guildFiles/localization")))
            .Returns(true);
        fileSystem.Setup(item => item.FileExists(preferencePath)).Returns(false);
        fileSystem.Setup(item => item.FileExists(translationPath)).Returns(true);
        fileSystem.Setup(item => item.ReadAllText(translationPath)).Returns("""{"fixture":"English"}""");

        var localization = new LocalizationService(NullLogger<LocalizationService>.Instance, fileSystem.Object);

        var text = localization.Get(123, "fixture");

        Assert.Equal("English", text);
        fileSystem.Verify(item => item.WriteAllText(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void SetGuildLanguage_UpdatesExistingJsonPreferenceAndCachedTranslations()
    {
        var directory = Directory.GetCurrentDirectory();
        var preferencePath = Path.Combine(directory, "guildFiles/localization", "123.json");
        var translationPath = Path.Combine(directory, "localization", "hu.json");
        var fileSystem = new Mock<IFileSystem>(MockBehavior.Strict);

        fileSystem.Setup(item => item.DirectoryExists(Path.Combine(directory, "guildFiles/localization")))
            .Returns(true);
        fileSystem.Setup(item => item.FileExists(translationPath)).Returns(true);
        fileSystem.Setup(item => item.ReadAllText(translationPath)).Returns("""{"fixture":"Magyar"}""");
        fileSystem.Setup(item => item.WriteAllText(preferencePath, "\"hu\""));

        var localization = new LocalizationService(NullLogger<LocalizationService>.Instance, fileSystem.Object);
        var setGuildLanguageUseCase = new SetGuildLanguageUseCase(new LegacyGuildLanguageRepository(localization));

        var changed = setGuildLanguageUseCase.Execute(123, " HU ");
        var text = localization.Get(123, "fixture");

        Assert.True(changed);
        Assert.Equal("Magyar", text);
        fileSystem.Verify(item => item.WriteAllText(preferencePath, "\"hu\""), Times.Once);
    }
}
