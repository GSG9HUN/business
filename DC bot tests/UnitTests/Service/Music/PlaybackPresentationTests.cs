using DC_bot.Constants;
using DC_bot.Interface.Service.IO;
using DC_bot.Service;
using DC_bot.Service.Music.Presentation;
using MelodiasMario.Playback.Core.Playback;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DC_bot_tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class PlaybackPresentationTests
{
    private static readonly CurrentTrackSnapshot Track = new(Guid.NewGuid(), "@everyone", "Track <@123>",
        TimeSpan.FromSeconds(63), TimeSpan.FromMinutes(90), false, 75.5f);

    [Theory]
    [InlineData("hu", "élő")]
    [InlineData("en", "live")]
    public void NowPlayingEscapesMentionsAndFormatsDurationOrLive(string language, string liveLabel)
    {
        var presenter = CreatePresenter(language);

        var normal = presenter.NowPlaying(7, new PlaybackControlOutcome(PlaybackControlStatus.Information, Track));
        var live = presenter.NowPlaying(7, new PlaybackControlOutcome(PlaybackControlStatus.Information,
            Track with { IsLiveStream = true }));

        Assert.True(normal.IsInformational);
        Assert.Contains("01:03 / 01:30:00", normal.Message);
        Assert.Contains("75.5%", normal.Message);
        Assert.Contains("Track <@\u200B123>", normal.Message, StringComparison.Ordinal);
        Assert.Contains("@\u200Beveryone", normal.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("@everyone", normal.Message, StringComparison.Ordinal);
        Assert.Contains($"01:03 / {liveLabel}", live.Message);
    }

    [Theory]
    [InlineData("en", true, "paused")]
    [InlineData("hu", false, "folytatódik")]
    public void PauseAndResumeKeepLocalizedTitleAndTrack(string language, bool paused, string expected)
    {
        var presenter = CreatePresenter(language);

        var result = presenter.PauseState(7, new PlaybackControlOutcome(PlaybackControlStatus.Applied, Track), paused);

        Assert.True(result.Success);
        Assert.Equal(paused ? LocalizationKeys.ResponsePauseTitle : LocalizationKeys.ResponseResumeTitle,
            result.ResponseTitleKey);
        Assert.Contains(expected, result.Message);
        Assert.Equal("@\u200Beveryone - Track <@\u200B123>", result.TrackDisplayName);
    }

    [Theory]
    [InlineData("hu", "mentését")]
    [InlineData("en", "saving")]
    public void ConfirmedTransportWithPendingStorageProducesWarning(string language, string text)
    {
        var presenter = CreatePresenter(language);
        var pending = new PlaybackControlOutcome(PlaybackControlStatus.PersistencePending, Track,
            Failure: new IOException("internal database details"));

        var pause = presenter.PauseState(7, pending, true);
        var volume = presenter.Volume(7, pending with { Track = null, VolumePercent = 80 });

        Assert.True(pause.Success && pause.HasWarning);
        Assert.True(volume.Success && volume.HasWarning);
        Assert.Equal(LocalizationKeys.ResponsePlaybackPendingTitle, pause.ResponseTitleKey);
        Assert.Contains(text, pause.Message);
        Assert.Equal(pause.Message, volume.Message);
        Assert.DoesNotContain("internal database details", volume.Message);
    }

    [Fact]
    public void AmplificationWarningOnlyAppliesToWritesAboveOneHundredPercent()
    {
        var presenter = CreatePresenter("en");

        var normal = presenter.Volume(7, new PlaybackControlOutcome(PlaybackControlStatus.Applied, VolumePercent: 100));
        var amplified = presenter.Volume(7, new PlaybackControlOutcome(PlaybackControlStatus.Applied, VolumePercent: 101));
        var current = presenter.Volume(7, new PlaybackControlOutcome(PlaybackControlStatus.Information, VolumePercent: 101));

        Assert.DoesNotContain("amplified", normal.Message);
        Assert.Contains("amplified", amplified.Message);
        Assert.True(current.IsInformational);
        Assert.Contains("101%", current.Message);
        Assert.DoesNotContain("amplified", current.Message);
    }

    private static PlaybackControlPresenter CreatePresenter(string language)
    {
        var fileSystem = new Mock<IFileSystem>();
        var path = Path.Combine(AppContext.BaseDirectory, "localization", language + ".json");
        fileSystem.Setup(f => f.FileExists(It.IsAny<string>())).Returns(true);
        fileSystem.Setup(f => f.ReadAllText(It.IsAny<string>())).Returns(File.ReadAllText(path));
        var localization = new LocalizationService(NullLogger<LocalizationService>.Instance, fileSystem.Object, true);
        localization.ApplyOwnerLanguage(7, language);
        return new PlaybackControlPresenter(localization, NullLogger<PlaybackControlPresenter>.Instance);
    }
}
