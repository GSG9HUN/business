using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Moq;

namespace MelodiasMario.Playlists.Tests.UnitTests.Playlists;

[Trait("Category", "Unit")]
public sealed class GetPlaylistDetailUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_InvalidName_DoesNotReadStorage()
    {
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);
        var getPlaylistDetailUseCase = new GetPlaylistDetailUseCase(playlistRepository.Object);

        var result = await getPlaylistDetailUseCase.ExecuteAsync(new PlaylistReference<PlaylistMetadata>.ByName(123, new string('a', 65)), CancellationToken.None);

        Assert.Equal(PlaylistDetailStatus.InvalidName, result.Status);
        Assert.Empty(result.Tracks);
        playlistRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_UnknownGuildName_DoesNotReadTracks()
    {
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);

        playlistRepository.Setup(item => item.GetByGuildAndNameAsync(123, "Mix", CancellationToken.None))
            .ReturnsAsync((PlaylistMetadata?)null);

        var getPlaylistDetailUseCase = new GetPlaylistDetailUseCase(playlistRepository.Object);

        var result = await getPlaylistDetailUseCase.ExecuteAsync(new PlaylistReference<PlaylistMetadata>.ByName(123, " Mix "), CancellationToken.None);

        Assert.Equal(PlaylistDetailStatus.NotFound, result.Status);
        Assert.Equal("Mix", result.PlaylistName);
        playlistRepository.Verify(item => item.GetTracksAsync(
            It.IsAny<long>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_NameAndIdPaths_ReadTheSameStoredOrder()
    {
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);
        var metadata = new PlaylistMetadata(42, 123, "Mix", null);
        IReadOnlyList<PlaylistTrack> expected = new[]
        {
            new PlaylistTrack(10, 42, 1, "youtube", "first", "https://example.invalid/first"),
            new PlaylistTrack(11, 42, 2, "youtube", "second", "https://example.invalid/second")
        };

        playlistRepository.Setup(item => item.GetByGuildAndNameAsync(123, "Mix", CancellationToken.None))
            .ReturnsAsync(metadata);
        playlistRepository.Setup(item => item.GetByIdAsync(42, CancellationToken.None))
            .ReturnsAsync(metadata);
        playlistRepository.Setup(item => item.GetTracksAsync(42, CancellationToken.None))
            .ReturnsAsync(expected);

        var getPlaylistDetailUseCase = new GetPlaylistDetailUseCase(playlistRepository.Object);

        var byName = await getPlaylistDetailUseCase.ExecuteAsync(new PlaylistReference<PlaylistMetadata>.ByName(123, "Mix"), CancellationToken.None);
        var byId = await new GetPlaylistMetadataUseCase(playlistRepository.Object).ExecuteAsync(42, CancellationToken.None);

        Assert.NotNull(byId);

        var details = await getPlaylistDetailUseCase.ExecuteAsync(new PlaylistReference<PlaylistMetadata>.Resolved(byId), CancellationToken.None);

        Assert.Equal(PlaylistDetailStatus.Found, byName.Status);
        Assert.Equal(expected, byName.Tracks);
        Assert.Equal(expected, details.Tracks);
    }

    [Fact]
    public async Task ExecuteAsync_EmptyPlaylist_IsFoundWithNoTracks()
    {
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);
        var metadata = new PlaylistMetadata(42, 123, "Mix", null);

        playlistRepository.Setup(item => item.GetByGuildAndNameAsync(123, "Mix", CancellationToken.None))
            .ReturnsAsync(metadata);
        playlistRepository.Setup(item => item.GetTracksAsync(42, CancellationToken.None))
            .ReturnsAsync(Array.Empty<PlaylistTrack>());

        var getPlaylistDetailUseCase = new GetPlaylistDetailUseCase(playlistRepository.Object);

        var result = await getPlaylistDetailUseCase.ExecuteAsync(new PlaylistReference<PlaylistMetadata>.ByName(123, "Mix"), CancellationToken.None);

        Assert.Equal(PlaylistDetailStatus.Found, result.Status);
        Assert.Empty(result.Tracks);
    }
}
