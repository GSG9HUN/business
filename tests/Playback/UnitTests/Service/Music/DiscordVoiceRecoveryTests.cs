using Lavalink4NET.Protocol.Payloads;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using Microsoft.Extensions.Logging.Abstractions;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

public sealed class DiscordVoiceRecoveryTests
{
    private static readonly RecoveryScope Scope = new(1, 1, 0, 12);
    private readonly GatewaySessions _gateway = new();
    private DiscordVoiceRecovery Create() => new(_gateway, NullLogger<DiscordVoiceRecovery>.Instance);

    [Fact]
    public async Task CacheMissUsesRestAndFailureDoesNotInventALeave()
    {
        var voice = Create();
        var state = await voice.ResolveAsync(7, new(null, null), 12,
            _ => Task.FromResult(new VoiceObservation(12, "session")), default);
        Assert.True(state.Complete);
        Assert.Same(state, await voice.ResolveAsync(7, state, 12, _ => throw new InvalidOperationException(), default));
        var unknown = await voice.ResolveAsync(7, state, 12, _ => throw new HttpRequestException(), default, force: true);
        Assert.Null(unknown.ChannelId);
        var observed = await voice.ResolveAsync(7, new(12, null), 12,
            _ => Task.FromResult(new VoiceObservation(25, "moved")), default);
        Assert.Equal(25UL, observed.ChannelId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RequiresBothEventsInEitherOrder(bool serverFirst)
    {
        var voice = Create();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        var pending = voice.RequestAsync(7, 42, Scope, _ => Task.CompletedTask, limit.Token);
        voice.OnState(7, 66, 12, "wrong-user");
        voice.OnServer(9, "other.test", "wrong-guild");
        voice.OnServer(7, null, "unavailable");
        void Server() => voice.OnServer(7, "voice.test", "pair");
        void State() => voice.OnState(7, 42, 12, "current");
        if (serverFirst)
        {
            Server();
            Assert.False(pending.IsCompleted);
            State();
        }
        else
        {
            State();
            Assert.False(pending.IsCompleted);
            Server();
        }

        var pair = await pending;
        Assert.Equal("pair", pair?.Token);
        Assert.Equal("current", pair?.SessionId);
    }

    [Fact]
    public async Task CancellationMoveAndNewReadyDiscardCredentials()
    {
        var voice = Create();
        using var stop = new CancellationTokenSource();
        var first = voice.RequestAsync(7, 42, Scope, _ => Task.CompletedTask, stop.Token);
        voice.OnServer(7, "old.test", "stale");
        stop.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        var second = voice.RequestAsync(7, 42, Scope, _ => Task.CompletedTask, default);
        voice.OnState(7, 42, 23, "moved");
        Assert.Null(await second);
        var third = voice.RequestAsync(7, 42, Scope, _ => Task.CompletedTask, default);
        voice.OnState(7, 42, 12, "current");
        _gateway.Created();
        voice.OnServer(7, "voice.test", "late");
        Assert.Null(await third);
    }

    [Fact]
    public void OnlyProgressOfSameOccurrenceCompletesAnOutage()
    {
        var monitor = new PlaybackInterruptionMonitor(new GuildPlaybackSessions(), NullLogger<PlaybackInterruptionMonitor>.Instance);
        static PlayerStateModel At(int second, int position, bool connected = true) =>
            new(DateTimeOffset.UnixEpoch.AddSeconds(second), TimeSpan.FromSeconds(position), connected, null);
        Assert.Null(monitor.ObserveSample(7, 1, 1, At(10, 4, false), 10));
        Assert.Null(monitor.ObserveSample(7, 1, 1, At(12, 4), 12));
        Assert.Null(monitor.ObserveSample(7, 1, 1, At(11, 6), 13));
        Assert.Equal(10L, monitor.ObserveSample(7, 1, 1, At(15, 5), 15));
        Assert.Null(monitor.ObserveSample(7, 1, 1, At(16, 6), 16));
        Assert.Null(monitor.ObserveSample(7, 1, 1, At(17, 7, false), 17));
        Assert.Null(monitor.ObserveSample(7, 2, 1, At(20, 10), 20));
    }
}
