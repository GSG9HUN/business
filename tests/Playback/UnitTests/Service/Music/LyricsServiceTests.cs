using Lavalink4NET;
using MelodiasMario.Discovery.Core.Lyrics;
using MelodiasMario.Discovery.Core.Lyrics.UseCases;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Search;
using MelodiasMario.Playback.Host.Runtime.Music.Discovery;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class LyricsServiceTests
{
    [Fact]
    public async Task MissingSeedDoesNotCallProvider()
    {
        var lyricsProvider = new Mock<ILyricsProvider>(MockBehavior.Strict);
        var getLyricsUseCase = new GetLyricsUseCase(lyricsProvider.Object);

        Assert.Null(await getLyricsUseCase.ExecuteAsync(null, default));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => getLyricsUseCase.ExecuteAsync("track", new CancellationToken(true)));
        lyricsProvider.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("", LocalizationKeys.DiscoveryNoTrack)]
    [InlineData("--page 101", LocalizationKeys.DiscoveryInvalid)]
    public async Task InvalidCommandDoesNotFetchLyrics(string input, string expected)
    {
        var discoveryClient = new Mock<IDiscoveryClient>(MockBehavior.Strict);
        var service = new LyricsService(discoveryClient.Object, Mock.Of<IAudioService>(), Mock.Of<ITrackSearchResolverService>(),
            new GuildPlaybackSessions(), Mock.Of<ILocalizationService>(), NullLogger<LyricsService>.Instance);
        var message = new Mock<IDiscordMessage>();
        message.SetupGet(item => item.Channel.Guild.Id).Returns(123);

        var result = await service.ExecuteAsync(message.Object, input);

        Assert.Equal(expected, result.ErrorCode);
        discoveryClient.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task LongLyricsUseBoundedDiscordPages()
    {
        var request = DiscordPaginationService.FromText("Lyrics", new string('a', 5000), 1);
        var first = await request.LoadPageAsync(1, default);
        Assert.True(first.PageCount > 1);
        Assert.InRange(first.Description.Length, 1, 3500);
    }
}
