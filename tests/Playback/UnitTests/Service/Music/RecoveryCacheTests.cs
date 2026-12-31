using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Internal;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.UseCases;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

public sealed class RecoveryCacheTests
{
    [Fact]
    public async Task PlayingGuildUsesLiveChannelsAndInvalidatesPreferenceOnChange()
    {
        var gate = new PersistentVoiceGate();
        var repository = new Mock<IPersistentVoiceRepository>(MockBehavior.Strict);
        repository.SetupSequence(x => x.GetTwentyFourSevenSettingsAsync(7, default))
            .ReturnsAsync(new TwentyFourSevenSettingsRecord(false, null, null))
            .ReturnsAsync(new TwentyFourSevenSettingsRecord(true, 21, 22));
        var sessions = new Mock<ILifecycleSessions>();
        sessions.Setup(x => x.GetRecoveryChannels(7)).Returns((11UL, 12UL));
        var useCase = new RecoverPersistentVoiceUseCase(
            gate,
            repository.Object,
            sessions.Object,
            new Mock<IQueueRepository>(MockBehavior.Strict).Object,
            new VoiceRecoveryCache(TimeProvider.System)
        );
        var destinations = new List<VoiceRecoveryDestination?>();
        Task Tick() => useCase.ExecuteAsync(7, _ => throw new InvalidOperationException(),
            (destination, _) =>
            {
                destinations.Add(destination);
                return Task.CompletedTask;
            }, () => true, default);

        await Tick();
        await Tick();
        gate.Invalidate(7);
        await Tick();
        repository.Verify(x => x.GetTwentyFourSevenSettingsAsync(7, default), Times.Exactly(2));
        Assert.Equal(new VoiceRecoveryDestination(11, 12, false), destinations[0]);
        Assert.Equal(destinations[0], destinations[1]);
        Assert.Equal(new VoiceRecoveryDestination(21, 22, true), destinations[2]);
    }

    [Fact]
    public void CheckpointsKeepSeeksPauseAndNewAttemptsButCoalesceNormalProgress()
    {
        var last = new PositionCheckpoint(1, Guid.NewGuid(), 50, false, 0);
        PositionCheckpoint After(int seconds) => last with
        {
            Timestamp = seconds * TimeProvider.System.TimestampFrequency,
            Seconds = last.Seconds + seconds
        };

        Assert.False(After(5).IsDirty(last));
        Assert.True(After(15).IsDirty(last));
        Assert.True((After(5) with
        {
            Seconds = 10
        }).IsDirty(last));
        Assert.True((After(5) with
        {
            Seconds = 180
        }).IsDirty(last));
        Assert.True((last with
        {
            Generation = 2
        }).IsDirty(last));
        Assert.True((last with
        {
            Attempt = Guid.NewGuid()
        }).IsDirty(last));
        var paused = last with
        {
            Paused = true
        };
        Assert.True(paused.IsDirty(last));
        Assert.False((paused with
        {
            Timestamp = After(120).Timestamp
        }).IsDirty(paused));
    }
}
