using System.Text.Json;
using DC_bot.BotControl;
using DC_bot.BotControl.Payloads;
using DC_bot.Interface.Service.Persistence.BotControl;
using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;
using DC_bot.Service.BotControl;
using DC_bot.Service.Music.PlaylistService;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DC_bot_tests.UnitTests.Service.BotControl;

[Trait("Category", "Unit")]
public sealed class PlaylistBotControlHandlerTests
{
    private readonly Mock<IPlaylistTrackRepository> _writer = new(MockBehavior.Strict);
    private readonly Mock<IPlaylistTrackProvider> _provider = new(MockBehavior.Strict);

    [Fact]
    public async Task AddTrackAsync_ReplayUsesDurableIdWithoutLoadingOrWritingAgain()
    {
        var command = Command(BotControlCommandTypes.AddSong,
            new PlaylistTrackCommandPayload("17", "Old name", "https://example.org/song"));
        _writer.Setup(item => item.CheckAppendAsync(new PlaylistMutationTarget(123, 17, null), "cmd", CancellationToken.None))
            .ReturnsAsync(new TrackChange(TrackChangeStatus.Added, 1));

        var result = await CreateHandler().AddTrackAsync(command, CancellationToken.None);

        Assert.True(result.Success);
        Assert.False(result.ShouldNotifyDiscord);
        _writer.VerifyAll();
        _provider.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ImportAsync_ProviderTimeoutReturnsFailureWithoutSaving()
    {
        var command = Command(BotControlCommandTypes.ImportPlaylist, new PlaylistImportCommandPayload(" Mix ", "spotify:playlist:abc"));
        _writer.Setup(item => item.CheckImportAsync(123, "Mix", "cmd", CancellationToken.None))
            .ReturnsAsync((TrackChange?)null);
        _provider.Setup(item => item.LoadAsync("spotify:playlist:abc", false, CancellationToken.None))
            .ThrowsAsync(new TimeoutException());

        var result = await CreateHandler().ImportAsync(command, CancellationToken.None);

        Assert.False(result.Success);
        Assert.Contains("UnknownError", result.ResultJson);
        _provider.VerifyAll();
        _writer.VerifyAll();
        _writer.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ImportAsync_InvalidSourceNeverCallsProvider()
    {
        var command = Command(BotControlCommandTypes.ImportPlaylist, new PlaylistImportCommandPayload("Mix", "file:///local"));
        var result = await CreateHandler().ImportAsync(command, CancellationToken.None);

        Assert.False(result.Success);
        Assert.Contains("InvalidPayload", result.ResultJson);
        _provider.VerifyNoOtherCalls();
        _writer.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(BotControlCommandTypes.AddSong)]
    [InlineData(BotControlCommandTypes.ImportPlaylist)]
    public async Task RecoveryCompletesCommittedCommandsWithoutDispatchingAgain(string type)
    {
        using var cancellation = new CancellationTokenSource();
        var ct = cancellation.Token;
        var command = Command(type, new { }) with { PlaylistSavedCount = 1 };
        var commands = new Mock<IBotControlCommandsRepository>(MockBehavior.Strict);
        commands.Setup(item => item.GetStartedAsync(ct)).ReturnsAsync(new[] { command });
        commands.Setup(item => item.MarkDoneAsync("cmd", It.IsAny<string>(), ct))
            .Callback(() => cancellation.Cancel())
            .Returns(Task.CompletedTask);
        var worker = new BotControlWorker(commands.Object, null!, null!, null!,
            new BotControlResultFactory(), NullLogger<BotControlWorker>.Instance);

        await worker.RunAsync(ct);

        commands.VerifyAll();
    }

    private PlaylistBotControlHandler CreateHandler()
    {
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict).Object;
        var mutations = new PlaylistTrackMutationService(
            new AddPlaylistTrackUseCase(playlistRepository, _writer.Object, _provider.Object),
            new ImportPlaylistUseCase(_writer.Object, _provider.Object),
            new RemovePlaylistTrackUseCase(playlistRepository, _writer.Object),
            NullLogger<PlaylistService>.Instance);

        return new PlaylistBotControlHandler(mutations, null!, null!, null!, null!, null!, null!, null!,
            new BotControlResultFactory(), null!);
    }

    private static BotControlCommandRecord Command(string type, object payload)
    {
        return new BotControlCommandRecord("cmd", 123, 42, type, BotControlCommandState.Started,
            JsonSerializer.Serialize(payload), null, DateTimeOffset.UtcNow, null, null, null);
    }
}
