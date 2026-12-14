using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Moq;

namespace MelodiasMario.Playlists.Tests.UnitTests.Playlists;

[Trait("Category", "Unit")]
public sealed class PlaylistTrackUseCaseTests
{
    [Theory]
    [InlineData("  ", false)]
    [InlineData("https://", false)]
    [InlineData("https://user:pass@example.org", false)]
    [InlineData("file:///local", false)]
    [InlineData("https://example.org/list", true)]
    [InlineData("ytsearch:some song", true)]
    [InlineData("some song", true)]
    public void SourceValidationPreservesSearchAndRejectsMalformedUrls(string source, bool valid)
    {
        Assert.Equal(valid, PlaylistSource.IsValid(source));
    }

    [Fact]
    public async Task AddUsesFirstMatchAndPinsTheResolvedName()
    {
        var ct = CancellationToken.None;
        var playlists = new Mock<IPlaylistRepository>(MockBehavior.Strict);
        var writer = new Mock<IPlaylistTrackRepository>(MockBehavior.Strict);
        var provider = new Mock<IPlaylistTrackProvider>(MockBehavior.Strict);
        var target = new PlaylistMutationTarget(123, 17, "Mix");
        var track = new PlaylistTrackInput("test", "first", "");
        playlists.Setup(item => item.GetByGuildAndNameAsync(123, "Mix", ct))
            .ReturnsAsync(new PlaylistMetadata(17, 123, "Mix", null));
        writer.Setup(item => item.CheckAppendAsync(target, null, ct)).ReturnsAsync((TrackChange?)null);
        provider.Setup(item => item.LoadAsync("song", true, ct))
            .ReturnsAsync(new[] { track, track with { TrackIdentifier = "second" } });
        writer.Setup(item => item.AppendAsync(target, track, null, ct))
            .ReturnsAsync(new TrackChange(TrackChangeStatus.Added, 1));
        var addPlaylistTrackUseCase = new AddPlaylistTrackUseCase(playlists.Object, writer.Object, provider.Object);

        var status = await addPlaylistTrackUseCase.ExecuteAsync(
            new PlaylistReference<PlaylistMutationTarget>.ByName(123, " Mix "), " song ", null, ct);

        Assert.Equal(TrackChangeStatus.Added, status);
        writer.VerifyAll();
    }

    [Fact]
    public async Task ImportCancellationAfterLoadDoesNotCommitPartialResults()
    {
        using var cancellation = new CancellationTokenSource();
        var ct = cancellation.Token;
        var writer = new Mock<IPlaylistTrackRepository>(MockBehavior.Strict);
        var provider = new Mock<IPlaylistTrackProvider>(MockBehavior.Strict);
        writer.Setup(item => item.CheckImportAsync(123, "Mix", null, ct)).ReturnsAsync((TrackChange?)null);
        provider.Setup(item => item.LoadAsync("song", false, ct))
            .Callback(() => cancellation.Cancel())
            .ReturnsAsync(new[] { new PlaylistTrackInput("test", "first", "") });
        var importPlaylistUseCase = new ImportPlaylistUseCase(writer.Object, provider.Object);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            importPlaylistUseCase.ExecuteAsync(123, "Mix", "song", null, ct));
        writer.VerifyAll();
        writer.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RemoveRejectsZeroWithoutReadingOrWriting()
    {
        var removePlaylistTrackUseCase = new RemovePlaylistTrackUseCase(
            new Mock<IPlaylistRepository>(MockBehavior.Strict).Object,
            new Mock<IPlaylistTrackRepository>(MockBehavior.Strict).Object);

        var status = await removePlaylistTrackUseCase.ExecuteAsync(
            new PlaylistReference<PlaylistMutationTarget>.ByName(123, "Mix"), 0, CancellationToken.None);

        Assert.Equal(TrackChangeStatus.InvalidTrackNumber, status);
    }
}
