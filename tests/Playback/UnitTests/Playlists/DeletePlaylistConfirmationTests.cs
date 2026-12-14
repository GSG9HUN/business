using DC_bot.Commands.SlashCommands.Playlist;
using DC_bot.Constants;
using DC_bot.Interface.Service.Localization;
using DC_bot.Interface.Service.Presentation;
using DC_bot.Interface.Service.SlashCommands;
using DSharpPlus.Entities;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Playlists;

[Trait("Category", "Unit")]
public sealed class DeletePlaylistConfirmationTests
{
    [Fact]
    public async Task Delete_DefaultConfirmationWarnsWithoutExecuting()
    {
        var slashCommandExecutor = new Mock<ISlashCommandExecutor>(MockBehavior.Strict);
        var slashInteractionContext = new Mock<ISlashInteractionContext>();
        var contextFactory = new Mock<ISlashInteractionContextFactory>();
        contextFactory.Setup(factory => factory.Create(null!)).Returns(slashInteractionContext.Object);
        var playlistSlashCommand = new PlaylistSlashCommand(
            slashCommandExecutor.Object, contextFactory.Object, Mock.Of<ILocalizationService>(), Mock.Of<IResponseBuilder>());

        await playlistSlashCommand.Delete(null!, "Mix");

        slashInteractionContext.Verify(context => context.RespondAsync(It.IsAny<DiscordEmbed>()), Times.Once);
        slashCommandExecutor.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Delete_ConfirmedDispatchesTrimmedGuildCommandOnce()
    {
        var slashCommandExecutor = new Mock<ISlashCommandExecutor>();
        var contextFactory = new Mock<ISlashInteractionContextFactory>();
        contextFactory.Setup(factory => factory.Create(null!)).Returns(Mock.Of<ISlashInteractionContext>());
        var playlistSlashCommand = new PlaylistSlashCommand(
            slashCommandExecutor.Object, contextFactory.Object, Mock.Of<ILocalizationService>(), Mock.Of<IResponseBuilder>());

        await playlistSlashCommand.Delete(null!, " Mix ", confirm: true);

        slashCommandExecutor.Verify(executor => executor.ExecuteAsync(
            It.Is<SlashCommandExecutionRequest>(request => request.CommandName == CommandNames.DeletePlaylist
                && request.Argument == "Mix" && request.RequireGuild),
            CancellationToken.None), Times.Once);
    }
}
