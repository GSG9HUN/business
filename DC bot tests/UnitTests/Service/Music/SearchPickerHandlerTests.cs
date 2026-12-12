using DC_bot.Commands.SlashCommands.Music;
using DC_bot.Commands.TextCommands.Music;
using DC_bot.Configuration;
using DC_bot.Constants;
using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.Localization;
using DC_bot.Interface.Service.Music.Playback.Models;
using DC_bot.Interface.Service.Presentation;
using DC_bot.Interface.Service.SlashCommands;
using DC_bot.Service.Music;
using DC_bot.Service.Music.Discovery;
using DC_bot.Service.Music.Lifecycle.Sessions;
using Lavalink4NET.Players;
using Lavalink4NET.Rest.Entities.Tracks;
using MelodiasMario.Playback.Core.Discovery;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace DC_bot_tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class SearchPickerHandlerTests
{
    private readonly Mock<ISearchPickerClient> _searchPickerClient = new(MockBehavior.Strict);
    private readonly GuildPlaybackSessions _sessions = new();
    private readonly Mock<IDiscordMessage> _message = new();
    private readonly Mock<IResponseBuilder> _responses = new();
    private readonly ILocalizationService _localization = Mock.Of<ILocalizationService>();

    public SearchPickerHandlerTests()
    {
        _message.SetupGet(item => item.Author.Id).Returns(42);
        _message.SetupGet(item => item.Channel.Guild.Id).Returns(123);
    }

    private SearchPickerHandler Handler() =>
        new(_searchPickerClient.Object, _sessions, _localization, NullLogger<SearchPickerHandler>.Instance, _responses.Object);

    [Theory]
    [InlineData(" ON ", true)]
    [InlineData("off", false)]
    [InlineData("status", null)]
    [InlineData("", null)]
    public async Task Configure_DelegatesOnlyTheAuthenticatedUser(string argument, bool? change)
    {
        _searchPickerClient.Setup(item => item.ConfigurePickerAsync(42, change, CancellationToken.None)).ReturnsAsync(change ?? true);

        var result = await Handler().ConfigureAsync(_message.Object, argument);

        Assert.True(result.Success);
        Assert.Equal(change is null, result.IsInformational);
        _searchPickerClient.VerifyAll();
    }

    [Fact]
    public async Task InvalidModeNeverTouchesStorage()
    {
        var result = await Handler().ConfigureAsync(_message.Object, "maybe");

        Assert.False(result.Success);
        Assert.Equal(LocalizationKeys.DiscoveryInvalid, result.ErrorCode);
        _searchPickerClient.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TextCommandUsesTheSamePreferenceOperation()
    {
        _message.SetupGet(item => item.Content).Returns("!searchpicker on");
        _searchPickerClient.Setup(item => item.ConfigurePickerAsync(42, true, CancellationToken.None)).ReturnsAsync(true);
        var command = new SearchPickerCommand(Handler(), _localization, _responses.Object, NullLogger<SearchPickerCommand>.Instance);

        await command.ExecuteAsync(_message.Object);

        _searchPickerClient.VerifyAll();
    }

    [Fact]
    public async Task SlashCommandRequiresGuildAndForwardsTheMode()
    {
        var executor = new Mock<ISlashCommandExecutor>();
        var context = Mock.Of<ISlashInteractionContext>();
        var command = new SearchPickerSlashCommand(executor.Object, Mock.Of<ISlashInteractionContextFactory>());

        await command.ExecuteAsync(context, "off");

        executor.Verify(item => item.ExecuteAsync(new SlashCommandExecutionRequest(
            CommandNames.SearchPicker, context, "off", true, true, true), CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task ReplacedSelectionCannotChooseOrCloseNewMenu()
    {
        var selections = new PickerSelections();
        using var first = selections.Begin(1, 42);
        using var second = selections.Begin(1, 42);
        first.Dispose();

        Assert.Null(await first.WaitAsync(TimeSpan.FromSeconds(1), default));
        Assert.False(first.Choose(1));
        Assert.True(second.Choose(2));
        Assert.False(second.Choose(3));
        Assert.Equal(2, await second.WaitAsync(TimeSpan.FromSeconds(1), default));
    }

    [Fact]
    public async Task CancelIsScopedToGuildAndUserAndTimeoutEndsWait()
    {
        var selections = new PickerSelections();
        using var current = selections.Begin(1, 42);
        using var other = selections.Begin(2, 42);

        selections.Cancel(1, 42);

        Assert.Null(await current.WaitAsync(TimeSpan.FromSeconds(1), default));
        Assert.True(other.IsCurrent);
        await Assert.ThrowsAsync<TimeoutException>(() => other.WaitAsync(TimeSpan.Zero, default));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            other.WaitAsync(TimeSpan.FromSeconds(1), new CancellationToken(true)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DelayedPreferenceCannotResurrectCancelledOrReplacedSession(bool cancelRequest)
    {
        var player = Mock.Of<ILavalinkPlayer>();
        var session = await _sessions.JoinAsync(123, () => Task.CompletedTask, () => Task.FromResult(player),
            _ => Task.CompletedTask, (_, _) => throw new InvalidOperationException());
        var reply = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _searchPickerClient.Setup(item => item.ConfigurePickerAsync(42, null, CancellationToken.None)).Returns(reply.Task);
        var handler = Handler();
        var pending = handler.SelectAsync(_message.Object, session, default!);

        if (cancelRequest)
        {
            handler.CancelPending(123, 42);
        }
        else
        {
            var ok = LeavePhaseState.Succeeded;
            await _sessions.LeaveAsync(123, _ => Task.FromResult(new LeaveResult(ok, ok, ok, ok, ok, ok, ok)));
        }

        reply.SetResult(false);
        Assert.Null(await pending);
        _searchPickerClient.VerifyAll();
    }

    public static IEnumerable<object[]> QueryModes =>
    [
        ["spotify:hello", "yt", TrackSearchMode.Spotify],
        ["sptfy:hello", "yt", TrackSearchMode.Spotify],
        ["https://music.youtube.com/watch?v=abc", "sp", TrackSearchMode.YouTubeMusic],
        ["hello", "sc", TrackSearchMode.SoundCloud],
        ["hello", "sp", TrackSearchMode.Spotify],
        ["hello", "ytm", TrackSearchMode.YouTubeMusic],
        ["hello", "unknown", TrackSearchMode.YouTube],
        ["https://example.org/song", "yt", TrackSearchMode.None],
    ];

    [Theory]
    [MemberData(nameof(QueryModes))]
    public void QueryModePreservesAliasesUrlsAndConfiguredDefaults(string input, string mode, TrackSearchMode expected)
    {
        var resolver = new TrackSearchResolverService(Options.Create(new SearchResolverOptions { DefaultQueryMode = mode }));

        Assert.Equal(expected, resolver.ResolveSearchMode(input));
    }
}
