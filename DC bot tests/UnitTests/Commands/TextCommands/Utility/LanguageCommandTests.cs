using DC_bot.Commands.TextCommands.Utility;
using DC_bot.Constants;
using DC_bot.Interface.Core;
using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.Localization;
using DC_bot.Interface.Service.Presentation;
using DC_bot.Service.Localization;
using MelodiasMario.Identity.Core.Language.UseCases;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DC_bot_tests.UnitTests.Commands.TextCommands.Utility;

[Trait("Category", "Unit")]
public sealed class LanguageCommandTests
{
    [Fact]
    public async Task ExecuteAsync_InvalidLanguage_RejectsBeforeReadingGuildContext()
    {
        var message = new Mock<IDiscordMessage>(MockBehavior.Strict);
        var userValidationService = new Mock<IUserValidationService>(MockBehavior.Strict);
        var responseBuilder = new Mock<IResponseBuilder>(MockBehavior.Strict);
        var localizationService = new Mock<ILocalizationService>(MockBehavior.Strict);
        var commandHelper = new Mock<ICommandHelper>(MockBehavior.Strict);

        userValidationService.Setup(item => item.IsBotUser(message.Object)).Returns(false);
        commandHelper.Setup(item => item.TryGetArgumentAsync(
            message.Object,
            responseBuilder.Object,
            It.IsAny<ILogger>(),
            CommandNames.Language,
            CancellationToken.None))
            .ReturnsAsync("invalid");
        responseBuilder.Setup(item => item.SendValidationErrorAsync(
            message.Object,
            LocalizationKeys.LanguageCommandInvalidLanguage,
            CancellationToken.None))
            .Returns(Task.CompletedTask);

        var command = new LanguageCommand(
            NullLogger<LanguageCommand>.Instance,
            userValidationService.Object,
            responseBuilder.Object,
            localizationService.Object,
            commandHelper.Object,
            new SetGuildLanguageUseCase(new LegacyGuildLanguageRepository(localizationService.Object)).Execute);

        await command.ExecuteAsync(message.Object);

        responseBuilder.Verify(item => item.SendValidationErrorAsync(
            message.Object,
            LocalizationKeys.LanguageCommandInvalidLanguage,
            CancellationToken.None), Times.Once);
        localizationService.VerifyNoOtherCalls();
        message.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_ValidLanguage_SavesNormalizedValueBeforeSuccessResponse()
    {
        var message = new Mock<IDiscordMessage>();
        var channel = new Mock<IDiscordChannel>();
        var guild = new Mock<IDiscordGuild>();
        var userValidationService = new Mock<IUserValidationService>(MockBehavior.Strict);
        var responseBuilder = new Mock<IResponseBuilder>(MockBehavior.Strict);
        var localizationService = new Mock<ILocalizationService>(MockBehavior.Strict);
        var commandHelper = new Mock<ICommandHelper>(MockBehavior.Strict);

        message.SetupGet(item => item.Channel).Returns(channel.Object);
        channel.SetupGet(item => item.Guild).Returns(guild.Object);
        guild.SetupGet(item => item.Id).Returns(123UL);
        userValidationService.Setup(item => item.IsBotUser(message.Object)).Returns(false);
        commandHelper.Setup(item => item.TryGetArgumentAsync(
            message.Object,
            responseBuilder.Object,
            It.IsAny<ILogger>(),
            CommandNames.Language,
            CancellationToken.None))
            .ReturnsAsync(" HU ");

        var sequence = new MockSequence();

        localizationService.InSequence(sequence).Setup(item => item.SaveLanguage(123, "hu"));
        responseBuilder.InSequence(sequence).Setup(item => item.SendSuccessAsync(
            message.Object,
            LocalizationKeys.LanguageCommandResponse,
            It.IsAny<object[]>()))
            .Returns(Task.CompletedTask);

        var command = new LanguageCommand(
            NullLogger<LanguageCommand>.Instance,
            userValidationService.Object,
            responseBuilder.Object,
            localizationService.Object,
            commandHelper.Object,
            new SetGuildLanguageUseCase(new LegacyGuildLanguageRepository(localizationService.Object)).Execute);

        await command.ExecuteAsync(message.Object);

        localizationService.Verify(item => item.SaveLanguage(123, "hu"), Times.Once);
        responseBuilder.Verify(item => item.SendSuccessAsync(
            message.Object,
            LocalizationKeys.LanguageCommandResponse,
            It.IsAny<object[]>()), Times.Once);
    }
}
