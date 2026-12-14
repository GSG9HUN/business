using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Moq;

namespace MelodiasMario.Playlists.Tests.UnitTests.Playlists;

[Trait("Category", "Unit")]
public sealed class CreatePlaylistUseCaseTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("first\nsecond")]
    [InlineData("first\rsecond")]
    public async Task ExecuteAsync_InvalidName_DoesNotAccessStorage(string? playlistName)
    {
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);
        var createPlaylistUseCase = new CreatePlaylistUseCase(playlistRepository.Object);

        var result = await createPlaylistUseCase.ExecuteAsync(123, playlistName, CancellationToken.None);

        Assert.Equal(PlaylistCreationStatus.InvalidName, result.Status);
        Assert.Null(result.PlaylistId);
        playlistRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_NormalizesNameAndReturnsCreatedId()
    {
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);
        var sequence = new MockSequence();
        var expected = new PlaylistCreationResult(PlaylistCreationStatus.Created, "My Mix", 42);

        playlistRepository.InSequence(sequence)
            .Setup(item => item.ExistsAsync(123, "My Mix", CancellationToken.None))
            .ReturnsAsync(false);
        playlistRepository.InSequence(sequence)
            .Setup(item => item.CreateEmptyAsync(123, "My Mix", CancellationToken.None))
            .ReturnsAsync(expected);

        var createPlaylistUseCase = new CreatePlaylistUseCase(playlistRepository.Object);

        var result = await createPlaylistUseCase.ExecuteAsync(123, "  My Mix  ", CancellationToken.None);

        Assert.Equal(expected, result);
        playlistRepository.Verify(item => item.CreateEmptyAsync(123, "My Mix", CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_ExistingName_DoesNotCreate()
    {
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);

        playlistRepository.Setup(item => item.ExistsAsync(123, "Mix", CancellationToken.None))
            .ReturnsAsync(true);

        var createPlaylistUseCase = new CreatePlaylistUseCase(playlistRepository.Object);

        var result = await createPlaylistUseCase.ExecuteAsync(123, "Mix", CancellationToken.None);

        Assert.Equal(PlaylistCreationStatus.AlreadyExists, result.Status);
        Assert.Null(result.PlaylistId);
        playlistRepository.Verify(item => item.CreateEmptyAsync(
            It.IsAny<ulong>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(PlaylistCreationStatus.AlreadyExists)]
    [InlineData(PlaylistCreationStatus.LimitReached)]
    public async Task ExecuteAsync_AtomicCreationRejects_ReturnsRepositoryOutcome(PlaylistCreationStatus status)
    {
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);
        var expected = new PlaylistCreationResult(status, "Mix", null);

        playlistRepository.Setup(item => item.ExistsAsync(123, "Mix", CancellationToken.None))
            .ReturnsAsync(false);
        playlistRepository.Setup(item => item.CreateEmptyAsync(123, "Mix", CancellationToken.None))
            .ReturnsAsync(expected);

        var createPlaylistUseCase = new CreatePlaylistUseCase(playlistRepository.Object);

        var result = await createPlaylistUseCase.ExecuteAsync(123, "Mix", CancellationToken.None);

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task ExecuteAsync_Cancelled_DoesNotAccessStorage()
    {
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);
        var createPlaylistUseCase = new CreatePlaylistUseCase(playlistRepository.Object);
        using var cancellationTokenSource = new CancellationTokenSource();

        cancellationTokenSource.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            createPlaylistUseCase.ExecuteAsync(123, "Mix", cancellationTokenSource.Token));

        playlistRepository.VerifyNoOtherCalls();
    }
}
