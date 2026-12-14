using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Moq;

namespace MelodiasMario.Playlists.Tests.UnitTests.Playlists;

[Trait("Category", "Unit")]
public sealed class SetPlaylistArtworkUseCaseTests
{
    [Theory]
    [InlineData(" ")]
    [InlineData("/relative")]
    [InlineData("file:///cover")]
    [InlineData("https://user:password@example.invalid/image")]
    public async Task ExecuteAsync_InvalidArtworkDoesNotWrite(string artworkUri)
    {
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);
        var setPlaylistArtworkUseCase = new SetPlaylistArtworkUseCase(playlistRepository.Object);

        var status = await setPlaylistArtworkUseCase.ExecuteAsync(
            new PlaylistMutationTarget(123, 17), artworkUri, CancellationToken.None);

        Assert.Equal(PlaylistMutationStatus.InvalidArtwork, status);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(" http://example.invalid/a ", "http://example.invalid/a")]
    public async Task ExecuteAsync_PreservesClearAndTrimSemantics(string? input, string? expected)
    {
        var target = new PlaylistMutationTarget(123, 17);
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);
        playlistRepository.Setup(item => item.SetArtworkAsync(target, expected, CancellationToken.None)).ReturnsAsync(true);
        var setPlaylistArtworkUseCase = new SetPlaylistArtworkUseCase(playlistRepository.Object);

        var status = await setPlaylistArtworkUseCase.ExecuteAsync(target, input, CancellationToken.None);

        Assert.Equal(PlaylistMutationStatus.Updated, status);
        playlistRepository.VerifyAll();
    }
}
