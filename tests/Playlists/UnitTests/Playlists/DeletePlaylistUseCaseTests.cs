using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Moq;

namespace MelodiasMario.Playlists.Tests.UnitTests.Playlists;

[Trait("Category", "Unit")]
public sealed class DeletePlaylistUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_MissingNameDoesNotDelete()
    {
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);
        playlistRepository.Setup(item => item.GetByGuildAndNameAsync(123, "Mix", CancellationToken.None))
            .ReturnsAsync((PlaylistMetadata?)null);
        var deletePlaylistUseCase = new DeletePlaylistUseCase(playlistRepository.Object);

        var status = await deletePlaylistUseCase.ExecuteAsync(new PlaylistReference<PlaylistMutationTarget>.ByName(123, " Mix "), CancellationToken.None);

        Assert.Equal(PlaylistMutationStatus.NotFound, status);
    }

    [Fact]
    public async Task ExecuteAsync_CancelledRequestDoesNotWrite()
    {
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);
        var deletePlaylistUseCase = new DeletePlaylistUseCase(playlistRepository.Object);
        var cancellationToken = new CancellationToken(true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            deletePlaylistUseCase.ExecuteAsync(new PlaylistReference<PlaylistMutationTarget>.Resolved(new PlaylistMutationTarget(123, 17)), cancellationToken));
    }
}
