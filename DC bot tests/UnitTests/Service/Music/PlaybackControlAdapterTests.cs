using DC_bot.BotControl;
using DC_bot.Interface.Service.Persistence.Playback;
using DC_bot.Service.Music.Lifecycle.Sessions;
using DC_bot.Service.Music.Playback;
using DC_bot.Startup.DependencyInjection;
using Lavalink4NET.Players;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.UseCases;
using MelodiasMario.Playback.Infrastructure.Lavalink.Playback;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace DC_bot_tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class PlaybackControlAdapterTests
{
    [Fact]
    public async Task RegisteredUseCasesReadThePlayerBoundThroughLegacyFacade()
    {
        var services = new ServiceCollection().AddMusicServices();
        var repository = new Mock<IPlaybackStateRepository>();
        services.AddSingleton(repository.Object);
        services.AddSingleton(Mock.Of<IPlaybackSessionValidator>());
        using var provider = services.BuildServiceProvider();
        var sessions = provider.GetRequiredService<GuildPlaybackSessions>();
        var player = Mock.Of<ILavalinkPlayer>(p => p.Volume == 0.75f);
        await sessions.JoinAsync(7, () => Task.CompletedTask, () => Task.FromResult(player),
            _ => Task.CompletedTask, (_, _) => throw new InvalidOperationException());

        var volume = await provider.GetRequiredService<GetVolumeUseCase>().ExecuteAsync(7);
        var track = await provider.GetRequiredService<GetCurrentTrackUseCase>().ExecuteAsync(7);

        Assert.Same(sessions.Store, provider.GetRequiredService<ILifecycleSessions>());
        Assert.Same(sessions.Store, provider.GetRequiredService<IPlaybackControlSessions>());
        Assert.Equal(75f, volume.VolumePercent);
        Assert.Equal(PlaybackControlStatus.NoTrack, track.Status);
        Assert.NotNull(provider.GetRequiredService<SeekPlaybackUseCase>());
        Assert.NotNull(provider.GetRequiredService<ForwardPlaybackUseCase>());
        Assert.NotNull(provider.GetRequiredService<RewindPlaybackUseCase>());
        Assert.NotNull(provider.GetRequiredService<RestartPlaybackUseCase>());
        Assert.NotNull(provider.GetRequiredService<SetVolumeUseCase>());
        Assert.NotNull(provider.GetRequiredService<PausePlaybackUseCase>());
        Assert.NotNull(provider.GetRequiredService<ResumePlaybackUseCase>());
        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SeekTransportUsesBoundPlayerAndForwardsCancellation()
    {
        var registry = new LavalinkPlayerRegistry();
        var player = new Mock<ILavalinkPlayer>(MockBehavior.Strict);
        var handle = registry.Bind(7, player.Object);
        var transport = new LavalinkControlTransport(registry);
        using var source = new CancellationTokenSource();
        var target = TimeSpan.FromMilliseconds(59999);
        player.Setup(p => p.SeekAsync(target, source.Token)).Returns(ValueTask.CompletedTask);

        await transport.SeekAsync(handle, target, source.Token);

        player.Verify(p => p.SeekAsync(target, source.Token), Times.Once);
        player.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SeekAlwaysPublishesPositionChangeInsteadOfPauseOrResume(bool paused)
    {
        var repository = new Mock<IPlaybackStateRepository>();
        var persistence = new PlaybackControlPersistence(repository.Object);
        using var source = new CancellationTokenSource();
        var position = TimeSpan.FromMilliseconds(179999);

        await persistence.SaveSeekAsync(7, position, paused, source.Token);

        repository.Verify(r => r.SetPlaybackPositionAsync(7, position, paused,
            MobileRealtimeEventNames.PlaybackPositionChanged, source.Token), Times.Once);
        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true, MobileRealtimeEventNames.PlaybackPaused)]
    [InlineData(false, MobileRealtimeEventNames.PlaybackResumed)]
    public async Task PositionWritePreservesMobileEventAndCancellation(bool paused, string expectedEvent)
    {
        var repository = new Mock<IPlaybackStateRepository>();
        var persistence = new PlaybackControlPersistence(repository.Object);
        using var source = new CancellationTokenSource();
        var position = TimeSpan.FromSeconds(19);

        await persistence.SavePositionAsync(7, position, paused, source.Token);

        repository.Verify(r => r.SetPlaybackPositionAsync(7, position, paused, expectedEvent, source.Token), Times.Once);
    }
}
