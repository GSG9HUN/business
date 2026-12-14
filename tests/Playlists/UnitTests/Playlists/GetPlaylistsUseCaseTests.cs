using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Moq;

namespace MelodiasMario.Playlists.Tests.UnitTests.Playlists;

[Trait("Category", "Unit")]
public sealed class GetPlaylistsUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_NoPlaylists_ReturnsEmptyList()
    {
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);

        playlistRepository.Setup(item => item.GetByGuildAsync(123, CancellationToken.None))
            .ReturnsAsync(Array.Empty<PlaylistSummary>());

        var getPlaylistsUseCase = new GetPlaylistsUseCase(playlistRepository.Object);

        var playlists = await getPlaylistsUseCase.ExecuteAsync(123, CancellationToken.None);

        Assert.Empty(playlists);
    }

    [Fact]
    public async Task ExecuteAsync_PreservesRepositoryOrderingAndMetadata()
    {
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);
        IReadOnlyList<PlaylistSummary> expected = new[]
        {
            new PlaylistSummary(1, 123, "A", 3, "https://example.invalid/cover"),
            new PlaylistSummary(2, 123, "B", 0, null)
        };

        playlistRepository.Setup(item => item.GetByGuildAsync(123, CancellationToken.None))
            .ReturnsAsync(expected);

        var getPlaylistsUseCase = new GetPlaylistsUseCase(playlistRepository.Object);

        var playlists = await getPlaylistsUseCase.ExecuteAsync(123, CancellationToken.None);

        Assert.Equal(expected, playlists);
    }
}
