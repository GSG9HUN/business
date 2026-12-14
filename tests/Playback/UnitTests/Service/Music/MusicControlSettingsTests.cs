using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.Models;
using MelodiasMario.Playback.Core.MusicSettings.UseCases;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.Internal;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class MusicControlSettingsTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    [InlineData(4, 2)]
    [InlineData(5, 3)]
    public void ThresholdRoundsUpWithAtLeastOneVote(int humans, int expected) =>
        Assert.Equal(expected, SkipVoting.RequiredVotes(humans));

    [Fact]
    public void OnlyRequesterOrConfiguredDjCanBypassAnEnabledVote()
    {
        Assert.True(SkipVoting.CanSkipWithoutVoting(true, "<@1>", 1, null, []));
        Assert.True(SkipVoting.CanSkipWithoutVoting(true, "<@!1>", 1, null, []));
        Assert.True(SkipVoting.CanSkipWithoutVoting(true, null, 1, 5, [3, 5]));
        Assert.True(SkipVoting.CanSkipWithoutVoting(false, null, 1, null, []));
        Assert.False(SkipVoting.CanSkipWithoutVoting(true, "<@11>", 1, 5, [3]));
    }

    [Fact]
    public void DeparturesUpdateThresholdAndRemoveVotesBeforeRejoin()
    {
        var voting = new SkipVoting();
        var attempt = Guid.NewGuid();
        ulong[] listeners = [1, 2, 3, 3];
        Assert.Equal((0, 2), voting.RegisterVote(1, 2, attempt, listeners, 9));
        Assert.Equal((1, 2), voting.RegisterVote(1, 2, attempt, listeners, 1));
        Assert.Equal((1, 2), voting.RegisterVote(1, 2, attempt, listeners, 1));
        Assert.Null(voting.Snapshot(1, 2, attempt, listeners).Voter);
        Assert.Equal(1UL, voting.Snapshot(1, 2, attempt, [1, 2]).Voter);
        voting.Depart(1, 2, 1);
        Assert.Equal(0, voting.Snapshot(1, 2, attempt, listeners).Count);
    }

    [Fact]
    public async Task AutoplayStatusNeedsNoVoiceAndChangesRequireTheCurrentChannel()
    {
        var settings = new Mock<IMusicSettingsRepository>();
        var sessions = new PlaybackSessionStore<object>(Mock.Of<IPlaybackTransport>());
        var session = await sessions.JoinAsync(123, () => Task.CompletedTask, () => Task.FromResult(new PlayerHandle(123)),
            _ => Task.CompletedTask, (_, _) => throw new InvalidOperationException());
        var transport = new Mock<IPlaybackControlTransport>();
        transport.Setup(t => t.GetVoiceChannelId(session.Player)).Returns(55UL);
        var useCase = new SetAutoplayUseCase(settings.Object, sessions, transport.Object);
        ulong? invalidated = null;
        var status = await useCase.ExecuteAsync(123, "status", _ => throw new InvalidOperationException(),
            id => invalidated = id, default);
        Assert.False(status.Enabled);
        var rejected = await useCase.ExecuteAsync(123, "on", _ => Task.FromResult<ulong?>(44), id => invalidated = id, default);
        Assert.Null(rejected.Enabled);
        Assert.Null(invalidated);
        var applied = await useCase.ExecuteAsync(123, "on", _ => Task.FromResult<ulong?>(55), id => invalidated = id, default);
        Assert.True(applied.Changed);
        Assert.Equal(123UL, invalidated);
        settings.Verify(s => s.SetAutoplayAsync(123, true, default), Times.Once);
    }

    [Fact]
    public async Task StatusIsReadOnlyAndDistinguishesDisconnectedFromUnavailable()
    {
        var sessions = new PlaybackSessionStore<object>(Mock.Of<IPlaybackTransport>());
        var queue = new Mock<IQueueRepository>();
        queue.Setup(q => q.GetQueuedItemsAsync(123, default)).ReturnsAsync(Array.Empty<QueueItemRecord>());
        var useCase = new GetMusicStatusUseCase(sessions, queue.Object);
        Assert.Equal(MusicHealth.Unchecked, (await useCase.ExecuteAsync(123, (_, _) => throw new InvalidOperationException(), default))?.Health);
        await sessions.JoinAsync(123, () => Task.CompletedTask, () => Task.FromResult(new PlayerHandle(123)),
            _ => Task.CompletedTask, (_, _) => throw new InvalidOperationException());
        Assert.Equal(MusicHealth.Unavailable, (await useCase.ExecuteAsync(123, (_, _) => throw new TimeoutException(), default))?.Health);
        Assert.Equal(MusicHealth.Ready, (await useCase.ExecuteAsync(123, (_, _) => Task.CompletedTask, default))?.Health);
        queue.Verify(q => q.GetQueuedItemsAsync(123, default), Times.Exactly(3));
        queue.VerifyNoOtherCalls();
    }

    [Fact]
    public void VotesCannotCrossGuildGenerationOrAttempt()
    {
        var voting = new SkipVoting();
        var attempt = Guid.NewGuid();
        voting.RegisterVote(1, 2, attempt, [1], 1);
        Assert.Null(voting.Snapshot(2, 2, attempt, [1]).Voter);
        Assert.Null(voting.Snapshot(1, 3, attempt, [1]).Voter);
        Assert.Null(voting.Snapshot(1, 2, Guid.NewGuid(), [1]).Voter);
        voting.Forget(1);
        Assert.Null(voting.Snapshot(1, 2, attempt, [1]).Voter);
    }
}
