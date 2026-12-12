using DC_bot.Commands.SlashCommands.Music;
using DC_bot.Commands.TextCommands.Music;
using DC_bot.Constants;
using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.Localization;
using DC_bot.Interface.Service.Music.Discovery;
using DC_bot.Interface.Service.Music.Playback.Models;
using DC_bot.Interface.Service.Presentation;
using DC_bot.Interface.Service.SlashCommands;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using MelodiasMario.Playback.Core.DiscoveryIntegration.UseCases;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DC_bot_tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class DiscoveryPlaybackRequestTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("changed")]
    [InlineData("current")]
    public async Task SaveUsesOneMatchingSnapshotOnly(string? uri)
    {
        var reader = new Mock<ICurrentTrackReader>();
        var discoveryClient = new Mock<IDiscoveryClient>(MockBehavior.Strict);
        var seed = new TrackSeed("youtube", "video", "encoded", "Title", "Artist", uri);
        reader.Setup(item => item.CaptureAsync(123, default)).ReturnsAsync(uri is null ? null : seed);
        var saveCurrentFavoriteUseCase = new SaveCurrentFavoriteUseCase(reader.Object, discoveryClient.Object);
        if (uri == "current")
        {
            discoveryClient.Setup(item => item.SaveAsync(42, seed, default)).ReturnsAsync(new SavedFavorite(7, seed.Encoded, seed.Title, seed.Author));
        }

        var result = await saveCurrentFavoriteUseCase.ExecuteAsync(123, 42, "current", default);

        Assert.Equal(uri == "current" ? 7L : (long?)null, result?.Id);
        reader.Verify(item => item.CaptureAsync(123, default), Times.Once);
        discoveryClient.VerifyAll();
    }

    [Fact]
    public async Task TextAndSlashUseTheSameFavoriteArguments()
    {
        var message = new Mock<IDiscordMessage>();
        message.SetupGet(item => item.Content).Returns("!favorite remove 17");
        var favoriteService = new Mock<IFavoriteService>();
        favoriteService.Setup(item => item.ExecuteAsync(message.Object, "remove 17", default))
            .ReturnsAsync(PlaybackControlResult.Succeeded("removed"));
        var command = new FavoriteCommand(favoriteService.Object, Mock.Of<ILocalizationService>(), Mock.Of<IResponseBuilder>(),
            NullLogger<FavoriteCommand>.Instance, null!);
        var executor = new Mock<ISlashCommandExecutor>();
        var context = Mock.Of<ISlashInteractionContext>();
        var slash = new FavoriteSlashCommand(executor.Object, Mock.Of<ISlashInteractionContextFactory>());

        await command.ExecuteAsync(message.Object);
        await slash.ExecuteAsync(context, "remove 17");

        favoriteService.VerifyAll();
        executor.Verify(item => item.ExecuteAsync(new SlashCommandExecutionRequest(
            CommandNames.Favorite, context, "remove 17", true, true, true), default), Times.Once);
    }
}
