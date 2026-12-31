using MelodiasMario.Playback.Contracts.BotCommands.Payloads;
using MelodiasMario.Playback.Core.AudioEffects;
using MelodiasMario.Playback.Core.AudioEffects.Internal;
using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Core.AudioEffects.UseCases;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Infrastructure.Lavalink.AudioEffects;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class AdvancedFilterTests
{
    private readonly PlaybackControlTarget _target = new(7, 7, 12);
    private readonly PlayerHandle _player = new(7);
    private readonly Mock<IAudioEffectPresetRepository> _presets = new();
    private readonly Mock<IPlaybackControlPersistence> _persistence = new();
    private readonly Mock<IAudioEffectsTransport> _transport = new();
    private readonly LavalinkFilterMapper _codec = new();
    private readonly PlaybackSessionStore<PlaybackFilterState> _sessions;
    private readonly FiltersUseCase _filters;
    private readonly HashSet<string> _supported = ["timescale", "karaoke", "equalizer", "rotation", "volume"];
    private PlaybackFilterState _remote = new();
    private PlaybackFilterState _staged = new();

    public AdvancedFilterTests()
    {
        var playback = new Mock<IPlaybackTransport>();
        playback.Setup(p => p.GetCurrentTrack(_player)).Returns("track");
        playback.Setup(p => p.MatchesTrackIdentity("track", "track")).Returns(true);
        _sessions = new(playback.Object);
        var controls = new Mock<IPlaybackControlTransport>();
        controls.Setup(c => c.GetVoiceChannelId(_player)).Returns(12UL);
        controls.Setup(c => c.GetVolumePercent(_player)).Returns(75f);
        _transport.Setup(t => t.ValidateAsync(_player, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _transport.Setup(t => t.GetSupportedFiltersAsync(It.IsAny<PlayerHandle>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_supported);
        _transport.Setup(t => t.ReadAsync(It.IsAny<PlayerHandle>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new AudioEffectsObservation(_remote, TimeSpan.FromSeconds(8), true));
        _transport.Setup(t => t.Stage(It.IsAny<PlayerHandle>(), It.IsAny<PlaybackFilterState>()))
            .Callback<PlayerHandle, PlaybackFilterState>((_, state) => _staged = state);
        _transport.Setup(t => t.CommitAsync(It.IsAny<PlayerHandle>(), It.IsAny<CancellationToken>()))
            .Callback(() => _remote = _staged).Returns(Task.CompletedTask);
        var workflow = new AudioEffectsWorkflow(_sessions, _transport.Object, controls.Object, _persistence.Object, _codec);
        var apply = new ApplyAudioEffectsUseCase(workflow, _sessions, _transport.Object, controls.Object, _codec);
        var get = new GetAudioEffectsUseCase(workflow, _sessions, controls.Object, _transport.Object);
        _filters = new(get, apply, new(get, apply), new(workflow, _sessions, _presets.Object, _codec), _presets.Object, _codec);
    }

    private Task<PlaybackSession> JoinAsync() =>
        _sessions.JoinAsync(7, () => Task.CompletedTask, () => Task.FromResult(_player),
            _ => Task.CompletedTask, (_, _) => throw new InvalidOperationException());

    private Task<AudioEffectsResult> RunAsync(string[] commands, bool mobile = false, bool manage = false) =>
        _filters.ExecuteAsync(_target, commands, mobile, _ => Task.FromResult(new PresetAccess(manage, 42, 12)), default);

    [Theory]
    [InlineData("advanced eqdb 0 -0.25")]
    [InlineData("advanced eqdb 1 4.75")]
    [InlineData("advanced eqdb 1.5 2")]
    [InlineData("advanced eqdb 15 1")]
    [InlineData("advanced eqdb 2 12.1")]
    [InlineData("advanced eq 2 -0.26")]
    [InlineData("advanced rate NaN")]
    [InlineData("advanced karaoke 1 1 220 0")]
    [InlineData("advanced rotation 1.01")]
    [InlineData("advanced vibrato 15 0.1")]
    public async Task InvalidEffectsFailBeforeAccessingPlayer(string command)
    {
        Assert.Equal(AudioEffectsStatus.InvalidAdvanced, (await RunAsync([command])).Status);
        _transport.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task MobileHalfDecibelBatchSurvivesPresetSaveAndReadback()
    {
        await JoinAsync();
        string[] commands = ["advanced eqdb 0 -0.5", "advanced eqdb 14 3.5"];
        Assert.Equal(AudioEffectsStatus.Applied, (await RunAsync(commands, mobile: true)).Status);
        var definition = _codec.Serialize(_remote);
        var restored = _codec.Deserialize(AudioEffectsStorageCodec.ToLavalinkFilters(definition));
        Assert.Equal(-0.5, EqualizerGainConverter.ToDecibels(restored.Equalizer!.Value.Single(b => b.Band == 0).Gain));
        Assert.Equal(3.5, EqualizerGainConverter.ToDecibels(restored.Equalizer!.Value.Single(b => b.Band == 14).Gain));
        Assert.Equal(definition, _codec.Serialize(restored));
    }

    [Fact]
    public async Task UnsupportedEffectIsFilteredFromListAndNeverDispatched()
    {
        await JoinAsync();
        _supported.Remove("karaoke");
        Assert.DoesNotContain("karaoke", (await RunAsync(["list"])).Names!);
        Assert.Equal(AudioEffectsStatus.Unsupported, (await RunAsync(["advanced karaoke on"])).Status);
        _transport.Verify(t => t.CommitAsync(_player, default), Times.Never);
    }

    [Theory]
    [InlineData(0, "{}")]
    [InlineData(3, "{}")]
    [InlineData(1, "{\"equalizer\":[{\"band\":1,\"gain\":1}]}")]
    [InlineData(2, "{")]
    [InlineData(2, "{\"equalizerUnit\":\"dB\",\"equalizer\":[{\"band\":1,\"gainDb\":2.25}]}")]
    [InlineData(2, "{\"equalizerUnit\":\"dB\",\"timescale\":{\"pitch\":9}}")]
    [InlineData(2, "{\"equalizerUnit\":\"dB\",\"equalizer\":[null]}")]
    [InlineData(2, "{\"equalizerUnit\":\"dB\",\"equalizer\":[{\"band\":1}]}")]
    [InlineData(2, "{\"equalizerUnit\":\"dB\",\"plugin\":{\"value\":1}}")]
    [InlineData(2, "{}")]
    [InlineData(2, "{\"equalizerUnit\":\"dB\",\"equalizer\":[{\"band\":0,\"gainDb\":13}]}")]
    public async Task UnsupportedOrMalformedPresetNeverTouchesPlayer(int version, string json)
    {
        _presets.Setup(p => p.GetAsync(7, "demo", default))
            .ReturnsAsync(new FilterPresetRecord("demo", version, json, 42, DateTimeOffset.UtcNow));
        Assert.Equal(AudioEffectsStatus.UnsupportedPreset, (await RunAsync(["custom apply Demo"])).Status);
        _transport.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DecibelPresetAppliesTheConvertedLavalinkGain()
    {
        const string definition = """{"equalizerUnit":"dB","equalizer":[{"band":1,"gainDb":12}]}""";
        await JoinAsync();
        _presets.Setup(p => p.GetAsync(7, "demo", default))
            .ReturnsAsync(new FilterPresetRecord("demo", AudioEffectsStorageCodec.SchemaVersion, definition, 42, DateTimeOffset.UtcNow));
        Assert.Equal(AudioEffectsStatus.Applied, (await RunAsync(["custom apply Demo"])).Status);
        Assert.Equal(1f, _remote.Equalizer!.Value.Single(b => b.Band == 1).Gain);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TimeoutOrMismatchKeepsPendingUntilAnIndependentRead(bool timeout)
    {
        var session = await JoinAsync();
        var previous = _remote;
        _transport.Setup(t => t.CommitAsync(_player, default)).Returns(() =>
        {
            _remote = timeout ? _staged : new PlaybackFilterState { Rotation = new(.25f) };
            return timeout ? Task.FromException(new TimeoutException()) : Task.CompletedTask;
        });

        Assert.Equal(AudioEffectsStatus.Unknown, (await RunAsync(["advanced karaoke on"])).Status);
        Assert.True(_sessions.HasPendingFilterChange(session));
        Assert.Same(previous, _sessions.GetConfirmedFilters(7));
        Assert.Same(previous, _staged);
        _persistence.Verify(p => p.SaveAudioEffectsAsync(7, It.IsAny<string>(), default), Times.Once);

        Assert.Equal(AudioEffectsStatus.Current, (await RunAsync(["show"])).Status);
        Assert.False(_sessions.HasPendingFilterChange(session));
        Assert.Same(_remote, _sessions.GetConfirmedFilters(7));
        _transport.Verify(t => t.CommitAsync(_player, default), Times.Once);
    }

    [Fact]
    public async Task OrderedMobileBatchCommitsOnceAndPreservesPluginsAndOutput()
    {
        var session = await JoinAsync();
        var reservation = _sessions.ReserveControl(session, "play");
        var attempt = Guid.NewGuid();
        _sessions.BeginAttempt(session, attempt, reservation);
        _sessions.BindAttempt(session, attempt, 42, "track");
        _sessions.CompleteAttempt(session, attempt);
        _sessions.ReleaseControl(reservation);
        _remote = _codec.Deserialize("{\"plugin\":{\"value\":1}}");
        var payload = new AudioEffectsCommandPayload(["speed 1.5", "pitch 0.8", "advanced rate 1.1",
            "bass medium", "advanced eqdb 1 12", "advanced karaoke on"]);
        Assert.True(payload.IsWellFormed());
        var result = await RunAsync(payload.Commands, true);
        Assert.Equal(AudioEffectsStatus.Applied, result.Status);
        Assert.Equal(75f, result.OutputPercent);
        Assert.Equal(new TimescaleFilter(1.5f, .8f, 1.1f), _remote.Timescale);
        Assert.Equal(1, _remote.AdditionalFilters!["plugin"].GetProperty("value").GetInt32());
        Assert.NotNull(_remote.Karaoke);
        Assert.Equal(1f, _remote.Equalizer!.Value.Single(b => b.Band == 1).Gain);
        _transport.Verify(t => t.CommitAsync(_player, default), Times.Once);
        _persistence.Verify(p => p.SaveSeekAsync(7, TimeSpan.FromSeconds(8), true, default), Times.Once);
    }

    [Fact]
    public async Task MobileDraftRequiresPermissionAndNeverCommitsToPlayer()
    {
        await JoinAsync();
        string[] commands = ["speed 1.5", "advanced eqdb 0 -12", "custom save Demo overwrite"];
        Assert.Equal(AudioEffectsStatus.Forbidden, (await RunAsync(commands, true)).Status);
        Assert.Equal(AudioEffectsStatus.Forbidden, (await RunAsync(["custom delete Demo"])).Status);
        Assert.Equal(AudioEffectsStatus.InvalidParameter, (await RunAsync(["speed 1.5", "pitch 9"], true)).Status);
        _transport.VerifyNoOtherCalls();
        _presets.VerifyNoOtherCalls();
        _presets.Setup(p => p.SaveAsync(7, "demo", 2, It.Is<string>(json =>
            json.Contains("\"gainDb\":-12") && json.Contains("\"speed\":1.5")), 42, true, default)).ReturnsAsync(true);
        Assert.Equal(AudioEffectsStatus.Saved, (await RunAsync(commands, true, true)).Status);
        _transport.Verify(t => t.CommitAsync(_player, default), Times.Never);
        Assert.Null(_remote.Timescale);
    }

    [Fact]
    public async Task VerifiedCommitWithStorageFailureKeepsConfirmedStateAndDoesNotReplay()
    {
        var session = await JoinAsync();
        _persistence.Setup(p => p.SaveAudioEffectsAsync(7,
            It.Is<string?>(s => s != null && s.Contains("karaoke")), default))
            .ThrowsAsync(new InvalidOperationException("Checkpoint failed"));
        var result = await RunAsync(["advanced karaoke on"]);
        Assert.Equal(AudioEffectsStatus.Applied, result.Status);
        Assert.NotNull(result.Failure);
        Assert.NotNull(_sessions.GetConfirmedFilters(7)!.Karaoke);
        Assert.False(_sessions.HasPendingFilterChange(session));
        _transport.Verify(t => t.CommitAsync(_player, default), Times.Once);
    }

    [Fact]
    public async Task CallerCancellationAfterDispatchReleasesControlButKeepsUncertainty()
    {
        var session = await JoinAsync();
        using var source = new CancellationTokenSource();
        _transport.Setup(t => t.CommitAsync(_player, source.Token))
            .Callback(source.Cancel).Returns(() => Task.FromCanceled(source.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _filters.ExecuteAsync(
            _target, ["advanced karaoke on"], false, _ => throw new InvalidOperationException(), source.Token));
        Assert.True(_sessions.HasPendingFilterChange(session));
        Assert.Equal(AudioEffectsStatus.Current, (await RunAsync(["show"])).Status);
        Assert.False(_sessions.HasPendingFilterChange(session));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReplacementRequiresVerifiedReadbackBeforePublication(bool matches)
    {
        var session = await JoinAsync();
        var confirmed = new PlaybackFilterState { Karaoke = new(1, 1, 220, 100) };
        _sessions.ConfirmFilters(session, confirmed);
        _sessions.BeginFilterChange(session, new());
        const LeavePhaseState ok = LeavePhaseState.Succeeded;
        var success = new LeaveResult(ok, ok, ok, ok, ok, ok, ok);
        await _sessions.LeaveAsync(7, _ => Task.FromResult(success));
        var replacement = new PlayerHandle(7);
        if (!matches)
        {
            _transport.Setup(t => t.CommitAsync(replacement, default)).Returns(Task.CompletedTask);
        }

        var restore = new RestoreAudioEffectsUseCase(_sessions, _transport.Object, _persistence.Object, _codec);
        var joining = _sessions.JoinAsync(7, () => Task.CompletedTask, () => Task.FromResult(replacement),
            player => restore.ExecuteAsync(player, default), (_, _) => Task.FromResult(success));
        if (matches)
        {
            var current = await joining;
            Assert.False(_sessions.HasPendingFilterChange(current));
            Assert.Equal(confirmed.Karaoke, _sessions.GetConfirmedFilters(7)!.Karaoke);
            _persistence.Verify(p => p.SaveAudioEffectsAsync(7, It.Is<string?>(s => s != null && s.Contains("karaoke")), default), Times.Once);
        }
        else
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => joining);
            Assert.Null(_sessions.CaptureCurrent(7));
            _persistence.Verify(p => p.SaveAudioEffectsAsync(7, It.IsAny<string?>(), default), Times.Never);
        }
    }
}
