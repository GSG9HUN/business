using DC_bot.Commands.SlashCommands.Music;
using DC_bot.Commands.SlashCommands.Queue;
using DC_bot.Commands.TextCommands.Music;
using DC_bot.Commands.TextCommands.Queue;
using DC_bot.Constants;
using DC_bot.Helper.Validation;
using DC_bot.Interface.Core;
using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.Localization;
using DC_bot.Interface.Service.Music;
using DC_bot.Interface.Service.Music.Playback.Models;
using DC_bot.Interface.Service.Music.Tracks;
using DC_bot.Interface.Service.Presentation;
using DC_bot.Interface.Service.SlashCommands;
using DC_bot.Service.Presentation;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Core.Queue.UseCases;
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

        await new QueueSlashCommand(executor.Object, factory).ExecuteAsync(context);
        await new HistorySlashCommand(executor.Object, factory).ExecuteAsync(context);
        await new QueueFindSlashCommand(executor.Object, factory).ExecuteAsync(context, "artist");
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
            (CommandNames.Queue, null), (CommandNames.History, null), (CommandNames.QueueFind, "artist"),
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
    public async Task QueueRequiresUserValidationAndHistoryOnlyRequiresGuild()
    {
        var queue = new Mock<IQueueRepository>(MockBehavior.Strict);
        var tracks = Mock.Of<IQueueTrackReader<ILavaLinkTrack>>();
        var responses = new Mock<IResponseBuilder>();
        var localization = Mock.Of<ILocalizationService>();
        var helper = new Mock<ICommandHelper>();
        var validation = Mock.Of<IUserValidationService>();
        await using var pagination = new DiscordPaginationService(responses.Object, localization,
            NullLogger<DiscordPaginationService>.Instance, Mock.Of<IHelpResponseBuilder>());
        var command = new QueueCommand(new GetQueueUseCase<ILavaLinkTrack>(queue.Object, tracks),
            validation, NullLogger<QueueCommand>.Instance, responses.Object, localization, helper.Object, pagination);
        var history = new HistoryCommand(new GetQueueHistoryUseCase(queue.Object), pagination, localization, responses.Object);
        var message = Mock.Of<IDiscordMessage>(m => m.Content == "!queue" && m.Channel.Guild.Id == 7UL);

        await command.ExecuteAsync(message);
        helper.Verify(h => h.TryValidateUserAsync(validation, responses.Object, message, default), Times.Once);
        queue.VerifyNoOtherCalls();
        message.Content = "!queue extra";
        await command.ExecuteAsync(message);
        responses.Verify(r => r.SendUsageAsync(message, CommandNames.Queue, default), Times.Once);
        queue.VerifyNoOtherCalls();

        message.Content = "!history";
        queue.Setup(q => q.GetRecentBatchesAsync(7, 25, default)).ReturnsAsync(Array.Empty<PlaybackBatchRecord>());
        await history.ExecuteAsync(message);
        responses.Verify(r => r.SendInfoAsync(message, LocalizationKeys.HistoryCommandEmpty), Times.Once);
        helper.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task QueueFindTextForwardsTheFullQueryWithoutVoiceValidation()
    {
        var music = new Mock<ILavaLinkService>(MockBehavior.Strict);
        var responses = new Mock<IResponseBuilder>();
        var message = Mock.Of<IDiscordMessage>(m => m.Content == "!queuefind Artist Title");
        music.Setup(m => m.QueueCommandAsync(message, null, CommandNames.QueueFind, "Artist Title", default))
            .ReturnsAsync(PlaybackControlResult.Succeeded("match"));
        await new QueueFindCommand(music.Object, NullLogger<QueueFindCommand>.Instance,
            responses.Object, Mock.Of<ILocalizationService>()).ExecuteAsync(message);
        responses.Verify(r => r.SendInfoAsync(message, LocalizationKeys.PlaybackCommandResponse, "match"), Times.Once);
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
