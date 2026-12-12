using DC_bot.Commands.SlashCommands.Music;
using DC_bot.Commands.TextCommands.Music;
using DC_bot.Constants;
using DC_bot.Helper.Validation;
using DC_bot.Interface.Core;
using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.Localization;
using DC_bot.Interface.Service.Music;
using DC_bot.Interface.Service.Music.Playback.Models;
using DC_bot.Interface.Service.Presentation;
using DC_bot.Interface.Service.SlashCommands;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DC_bot_tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class PlaybackCommandRoutingTests
{
    [Fact]
    public async Task SlashRoutesKeepTheirGuildAndDeferredResponsePolicy()
    {
        var executor = new Mock<ISlashCommandExecutor>();
        var context = Mock.Of<ISlashInteractionContext>();
        var factory = Mock.Of<ISlashInteractionContextFactory>();

        await new SeekSlashCommand(executor.Object, factory).ExecuteAsync(context, "01:15");
        await new ForwardSlashCommand(executor.Object, factory).ExecuteAsync(context, "45");
        await new RewindSlashCommand(executor.Object, factory).ExecuteAsync(context, "20");
        await new RestartSlashCommand(executor.Object, factory).ExecuteAsync(context);
        await new NowPlayingSlashCommand(executor.Object, factory).ExecuteAsync(context);
        await new PauseSlashCommand(executor.Object, factory).ExecuteAsync(context);
        await new ResumeSlashCommand(executor.Object, factory).ExecuteAsync(context);
        await new VolumeSlashCommand(executor.Object, factory).ExecuteAsync(context, null);
        await new VolumeSlashCommand(executor.Object, factory).ExecuteAsync(context, "120");

        foreach (var (name, value) in new (string, string?)[]
        {
            (CommandNames.Seek, "01:15"), (CommandNames.Forward, "45"), (CommandNames.Rewind, "20"),
            (CommandNames.Restart, null), (CommandNames.NowPlaying, null), (CommandNames.Pause, null), (CommandNames.Resume, null),
            (CommandNames.Volume, null), (CommandNames.Volume, "120")
        })
        {
            var request = new SlashCommandExecutionRequest(name, context, value, true, true, true);
            executor.Verify(e => e.ExecuteAsync(request, default), Times.Once);
        }

        executor.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PositionTextCommandsForwardArgumentsAndResponsesOnce()
    {
        var music = new Mock<ILavaLinkService>(MockBehavior.Strict);
        var responses = new Mock<IResponseBuilder>();
        var validation = Mock.Of<IUserValidationService>();
        var localization = Mock.Of<ILocalizationService>();
        var helper = new Mock<ICommandHelper>();
        var member = Mock.Of<IDiscordMember>();
        var seek = Mock.Of<IDiscordMessage>(m => m.Content == "!seek 01:15");
        var forward = Mock.Of<IDiscordMessage>(m => m.Content == "!forward 45");
        var rewind = Mock.Of<IDiscordMessage>(m => m.Content == "!rewind 20");
        var restart = Mock.Of<IDiscordMessage>(m => m.Content == "!restart");
        var result = PlaybackControlResult.Warning("Pending");
        helper.Setup(h => h.TryValidateUserAsync(validation, responses.Object, It.IsAny<IDiscordMessage>(), default))
            .ReturnsAsync(new UserValidationResult(true, string.Empty, member));
        music.Setup(m => m.SeekAsync(seek, member, "01:15", CancellationToken.None)).ReturnsAsync(result);
        music.Setup(m => m.ForwardAsync(forward, member, "45", default)).ReturnsAsync(result);
        music.Setup(m => m.RewindAsync(rewind, member, "20", default)).ReturnsAsync(result);
        music.Setup(m => m.RestartAsync(restart, member, default)).ReturnsAsync(result);

        await new SeekCommand(music.Object, validation, NullLogger<SeekCommand>.Instance,
            responses.Object, localization, helper.Object).ExecuteAsync(seek);
        await new ForwardCommand(music.Object, validation, NullLogger<ForwardCommand>.Instance,
            responses.Object, localization, helper.Object).ExecuteAsync(forward);
        await new RewindCommand(music.Object, validation, NullLogger<RewindCommand>.Instance,
            responses.Object, localization, helper.Object).ExecuteAsync(rewind);
        await new RestartCommand(music.Object, validation, NullLogger<RestartCommand>.Instance,
            responses.Object, localization, helper.Object).ExecuteAsync(restart);

        music.VerifyAll();
        foreach (var message in new[] { seek, forward, rewind, restart })
        {
            responses.Verify(r => r.SendPlaybackResultAsync(message, result, default), Times.Once);
        }

        responses.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TextCommandsForwardPendingWarningExactlyOnce(bool pause)
    {
        var music = new Mock<ILavaLinkService>();
        var responses = new Mock<IResponseBuilder>();
        var validation = Mock.Of<IUserValidationService>();
        var localization = Mock.Of<ILocalizationService>();
        var helper = new Mock<ICommandHelper>();
        var message = Mock.Of<IDiscordMessage>(m => m.Content == (pause ? "!pause" : "!resume"));
        var member = Mock.Of<IDiscordMember>();
        var pending = PlaybackControlResult.Warning("Pending");
        helper.Setup(h => h.TryValidateUserAsync(validation, responses.Object, message, default))
            .ReturnsAsync(new UserValidationResult(true, string.Empty, member));
        music.Setup(m => m.PauseAsync(message, member, default)).ReturnsAsync(pending);
        music.Setup(m => m.ResumeAsync(message, member, default)).ReturnsAsync(pending);

        if (pause)
        {
            await new PauseCommand(music.Object, validation, NullLogger<PauseCommand>.Instance,
                responses.Object, localization, helper.Object).ExecuteAsync(message);
        }
        else
        {
            await new ResumeCommand(music.Object, validation, NullLogger<ResumeCommand>.Instance,
                responses.Object, localization, helper.Object).ExecuteAsync(message);
        }

        responses.Verify(r => r.SendPlaybackResultAsync(message, pending, default), Times.Once);
        responses.VerifyNoOtherCalls();
    }
}
