using Lavalink4NET;
using Lavalink4NET.Players;
using MelodiasMario.Discovery.Core.Recommendations;
using MelodiasMario.Discovery.Core.Recommendations.UseCases;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.UseCases;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Search;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Tracks;
using MelodiasMario.Playback.Host.Runtime.Music.Discovery;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Models;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using MelodiasMario.Playback.Host.Runtime.Music.Tracks;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class RecommendationServiceTests
{
    [Theory]
    [InlineData("spotify", "123", "sprec:mix:track:123")]
    [InlineData("YouTube", "a&b", "https://www.youtube.com/watch?v=a%26b&list=RDa%26b")]
    public async Task UsesOnlySupportedRadioPrefixes(string source, string identifier, string radio)
    {
        var provider = new Mock<IRecommendationProvider>(MockBehavior.Strict);
        provider.Setup(item => item.LoadRadioAsync(radio, default)).ReturnsAsync(new[] { "track" });
        var recommendations = new GetRecommendationsUseCase(provider.Object);

        Assert.Equal("track", Assert.Single(await recommendations.ExecuteAsync(source, identifier, default)));
        Assert.Empty(await recommendations.ExecuteAsync("unknown", identifier, default));
        Assert.Empty(await recommendations.ExecuteAsync(source, null, default));
        provider.VerifyAll();
    }

    [Fact]
    public async Task UnavailableRadioReturnsToManualPlaybackWithoutQueueWrites()
    {
        var settings = new Mock<IMusicSettingsRepository>();
        settings.Setup(item => item.GetAutoplayAsync(123, default)).ReturnsAsync(true);
        var queue = new Mock<IQueueRepository>(MockBehavior.Strict);
        var discoveryClient = new Mock<IDiscoveryClient>(MockBehavior.Strict);
        discoveryClient.Setup(item => item.RecommendAsync(null, "youtube", "id", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DiscoveryUnavailableException("ProviderTimeout", 504));
        var service = new RecommendationService(Mock.Of<IAudioService>(), discoveryClient.Object, Mock.Of<ITrackSearchResolverService>(),
            new LavalinkTrackSerializer(), new SetAutoplayUseCase(settings.Object, Mock.Of<IPlaybackControlSessions>(), Mock.Of<IPlaybackControlTransport>()),
            settings.Object, queue.Object, new GuildPlaybackSessions(), Mock.Of<ILocalizationService>(),
            NullLogger<RecommendationService>.Instance);
        var session = new PlaybackSession(123, 1, Mock.Of<ILavalinkPlayer>());
        const string encoded = "QAAAQwIABFNvbmcABkF1dGhvcgAAAAAAACcQAAJpZAABABNodHRwczovL3lvdXR1LmJlL2lkAAd5b3V0dWJlAAAAAAAAAAA=";
        var item = new QueueItemRecord(1, 123, 1, encoded, null, null, null, default, null, null, default, null, null);

        Assert.False(await service.TryEnqueueAsync(session, item));

        discoveryClient.VerifyAll();
        queue.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DisabledAutoplayDoesNotReadTracksOrTouchQueue()
    {
        var settings = new Mock<IMusicSettingsRepository>();
        settings.Setup(item => item.GetAutoplayAsync(123, default)).ReturnsAsync(false);
        var queue = new Mock<IQueueRepository>(MockBehavior.Strict);
        var discoveryClient = new Mock<IDiscoveryClient>(MockBehavior.Strict);
        var serializer = new Mock<ITrackSerializer>(MockBehavior.Strict);
        var service = new RecommendationService(Mock.Of<IAudioService>(), discoveryClient.Object, Mock.Of<ITrackSearchResolverService>(),
            serializer.Object, new SetAutoplayUseCase(settings.Object, Mock.Of<IPlaybackControlSessions>(), Mock.Of<IPlaybackControlTransport>()),
            settings.Object, queue.Object, new GuildPlaybackSessions(), Mock.Of<ILocalizationService>(),
            NullLogger<RecommendationService>.Instance);
        var session = new PlaybackSession(123, 1, Mock.Of<ILavalinkPlayer>());
        var item = new QueueItemRecord(1, 123, 1, "encoded", null, null, null, default, null, null, default, null, null);

        Assert.False(await service.TryEnqueueAsync(session, item));

        settings.VerifyAll();
        queue.VerifyNoOtherCalls();
        discoveryClient.VerifyNoOtherCalls();
        serializer.VerifyNoOtherCalls();
    }
}
