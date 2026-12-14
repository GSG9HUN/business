using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Moq;

namespace MelodiasMario.Playlists.Tests.UnitTests.Playlists;

[Trait("Category", "Unit")]
public sealed class RenamePlaylistUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_NormalizesBothNamesAndReportsConcurrentConflict()
    {
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);
        var target = new PlaylistMutationTarget(123, 17, "Mix");
        playlistRepository.Setup(item => item.GetByGuildAndNameAsync(123, "Mix", CancellationToken.None))
            .ReturnsAsync(new PlaylistMetadata(17, 123, "Mix", null));
        playlistRepository.Setup(item => item.ExistsAsync(123, "New", CancellationToken.None)).ReturnsAsync(false);
        playlistRepository.Setup(item => item.RenameAsync(target, "New", CancellationToken.None))
            .ReturnsAsync(PlaylistMutationStatus.AlreadyExists);
        var renamePlaylistUseCase = new RenamePlaylistUseCase(playlistRepository.Object);

        var status = await renamePlaylistUseCase.ExecuteAsync(new PlaylistReference<PlaylistMutationTarget>.ByName(123, " Mix "), " New ", CancellationToken.None);

        Assert.Equal(PlaylistMutationStatus.AlreadyExists, status);
        playlistRepository.VerifyAll();
    }

    [Fact]
    public async Task ExecuteAsync_InvalidDestinationSkipsLookup()
    {
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);
        var renamePlaylistUseCase = new RenamePlaylistUseCase(playlistRepository.Object);

        var status = await renamePlaylistUseCase.ExecuteAsync(new PlaylistReference<PlaylistMutationTarget>.ByName(123, "Mix"), "bad\nname", CancellationToken.None);

        Assert.Equal(PlaylistMutationStatus.InvalidName, status);
    }
}
