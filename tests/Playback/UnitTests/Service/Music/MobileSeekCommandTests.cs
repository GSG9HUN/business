using System.Text.Json;
using MelodiasMario.Playback.Contracts.BotCommands.Payloads;
using MelodiasMario.Playback.Contracts.BotCommands.V1;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.BotCommands.Models;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.UseCases;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.BotControl;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music;
using MelodiasMario.Playback.Host.Runtime.BotControl;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class MobileSeekCommandTests
{
    private readonly PlaybackControlFixture _playback = new();

    [Fact]
    public async Task Seek_RejectsReplacedPlaybackAttempt()
    {
        var session = await _playback.StartAsync();
        var original = _playback.Sessions.GetReadyOccurrence(session)!.Value;
        var replacement = _playback.StartAttempt(session);
        var seekPlaybackUseCase = new SeekPlaybackUseCase(_playback.Positions);

        var result = await seekPlaybackUseCase.ExecuteAsync(_playback.Target, "60", original.AttemptId);

        Assert.Equal(PlaybackControlStatus.Superseded, result.Status);
        Assert.Equal(new PlaybackOccurrence(replacement, original.QueueItemId),
            _playback.Sessions.GetReadyOccurrence(session));
        VerifyNoSideEffects();
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task Seek_RejectsLiveOrNonSeekableTracks(bool live, bool seekable)
    {
        var session = await _playback.StartAsync();
        var attempt = _playback.Sessions.GetReadyAttemptId(session)!.Value;
        _playback.Transport.Setup(t => t.ReadTrack(_playback.Player))
            .Returns(_playback.Track with
            {
                IsLiveStream = live,
                IsSeekable = seekable
            });
        var seekPlaybackUseCase = new SeekPlaybackUseCase(_playback.Positions);

        var result = await seekPlaybackUseCase.ExecuteAsync(_playback.Target, "60", attempt);

        Assert.Equal(PlaybackControlStatus.TrackNotSeekable, result.Status);
        VerifyNoSideEffects();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Seek_PreservesPauseAndOccurrenceIdentity(bool paused)
    {
        var session = await _playback.StartAsync();
        var occurrence = _playback.Sessions.GetReadyOccurrence(session)!.Value;
        _playback.Transport.Setup(t => t.ReadTrack(_playback.Player))
            .Returns(_playback.Track with
            {
                IsPaused = paused
            });
        var seekPlaybackUseCase = new SeekPlaybackUseCase(_playback.Positions);

        var result = await seekPlaybackUseCase.ExecuteAsync(_playback.Target, "60", occurrence.AttemptId);

        Assert.Equal(PlaybackControlStatus.Applied, result.Status);
        Assert.Equal(occurrence, _playback.Sessions.GetReadyOccurrence(session));
        _playback.Transport.Verify(t => t.SeekAsync(_playback.Player, TimeSpan.FromMinutes(1), default), Times.Once);
        _playback.Persistence.Verify(p => p.SaveSeekAsync(7, TimeSpan.FromMinutes(1), paused, default), Times.Once);
        _playback.Persistence.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DispatcherPassesOriginalAttemptAndAbsoluteSecondsToMobileOverload()
    {
        var attempt = Guid.NewGuid();
        var command = CreateCommand(new SeekPlaybackCommandPayload(60, attempt));
        var context = new BotControlExecutionContext(7, 42, 12, 14, false);
        var runtime = new BotControlRuntimeContext(Mock.Of<IDiscordMessage>(), Mock.Of<IDiscordMember>());
        var contexts = new Mock<IBotControlContextResolver>();
        contexts.Setup(c => c.ResolveAsync(command, null, default)).ReturnsAsync(context);
        var runtimes = new Mock<IBotControlRuntimeResolver>();
        runtimes.Setup(r => r.ResolveAsync(command, context, default)).ReturnsAsync(runtime);
        var music = new Mock<ILavaLinkService>(MockBehavior.Strict);
        music.Setup(m => m.SeekAsync(runtime.Message, runtime.Member, "60", attempt, default))
            .ReturnsAsync(PlaybackControlResult.Succeeded("OK"));
        var dispatcher = new BotControlCommandDispatcher(null!, new BotControlResultFactory(), contexts.Object,
            music.Object, null!, null!, runtimes.Object, null!, null!, null!, null!, null!);

        var result = await dispatcher.DispatchAsync(command);

        Assert.True(result.Success);
        music.Verify(m => m.SeekAsync(runtime.Message, runtime.Member, "60", attempt, default), Times.Once);
        music.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DispatcherRejectsMissingOrEmptyAttemptBeforeResolvingPlayer(bool missing)
    {
        var command = CreateCommand(missing
            ? new
            {
                PositionSeconds = 12
            }
            : new SeekPlaybackCommandPayload(12, Guid.Empty));
        var contexts = new Mock<IBotControlContextResolver>();
        var dispatcher = new BotControlCommandDispatcher(null!, new BotControlResultFactory(), contexts.Object,
            null!, null!, null!, null!, null!, null!, null!, null!, null!);

        var result = await dispatcher.DispatchAsync(command);

        Assert.False(result.Success);
        Assert.Contains("InvalidSeekRequest", result.ResultJson);
        contexts.VerifyNoOtherCalls();
    }

    private static BotControlCommandRecord CreateCommand(object payload) =>
        new("cmd", 7, 42, BotControlCommandTypes.Seek, BotControlCommandState.Started,
            JsonSerializer.Serialize(payload), null, DateTimeOffset.UtcNow, null, null, null);

    private void VerifyNoSideEffects()
    {
        _playback.Transport.Verify(t => t.SeekAsync(_playback.Player, It.IsAny<TimeSpan>(),
            It.IsAny<CancellationToken>()), Times.Never);
        _playback.Persistence.VerifyNoOtherCalls();
    }
}
