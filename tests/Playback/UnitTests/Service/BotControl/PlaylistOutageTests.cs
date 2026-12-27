using MelodiasMario.Playback.Contracts.BotCommands.V1;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.BotCommands.Models;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.BotControl;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music;
using MelodiasMario.Playback.Host.Runtime.BotControl;
using MelodiasMario.Playback.Infrastructure.BotCommands;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.BotControl;

[Trait("Category", "Unit")]
public sealed class PlaylistOutageTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task InterruptedImport_WaitsForOwnerWhilePauseAndSkipComplete(bool committed)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var ct = timeout.Token;
        var import = Command(BotControlCommandTypes.ImportPlaylist);
        var pause = Command(BotControlCommandTypes.Pause);
        var skip = Command(BotControlCommandTypes.Skip);
        var ownerReached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseOwner = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var settled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var recovery = new Mock<IPlaylistCommandRecovery>(MockBehavior.Strict);
        recovery.Setup(item => item.SettleAsync(import, It.IsAny<CancellationToken>()))
            .Returns((BotControlCommandRecord _, CancellationToken token) =>
            {
                ownerReached.TrySetResult();
                return releaseOwner.Task.WaitAsync(token);
            });

        var commands = new Mock<IBotControlCommandsRepository>(MockBehavior.Strict);
        commands.Setup(item => item.GetStartedAsync(ct)).ReturnsAsync(new[] { import });
        var pending = new Queue<BotControlCommandRecord>([pause, skip]);
        commands.Setup(item => item.ClaimNextPendingAsync(ct)).ReturnsAsync(() => pending.TryDequeue(out var next) ? next : null);
        commands.Setup(item => item.MarkDoneAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback((string id, string _, CancellationToken _) =>
            {
                if (id == import.CommandId)
                {
                    settled.TrySetResult(true);
                }
            }).Returns(Task.CompletedTask);
        commands.Setup(item => item.MarkFailedAsync(import.CommandId, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => settled.TrySetResult(false)).Returns(Task.CompletedTask);

        var drained = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var notifier = new Mock<IBotControlCommandNotifier>();
        notifier.Setup(item => item.EnsureListeningAsync(ct)).Returns(ownerReached.Task.WaitAsync(ct));
        notifier.Setup(item => item.WaitForCommandAsync(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken token) =>
            {
                drained.TrySetResult();
                return Task.Delay(Timeout.Infinite, token);
            });
        var context = new BotControlExecutionContext(123, 42, 1, 2, false);
        var runtime = new BotControlRuntimeContext(Mock.Of<IDiscordMessage>(), Mock.Of<IDiscordMember>());
        var contexts = new Mock<IBotControlContextResolver>();
        contexts.Setup(item => item.ResolveAsync(It.IsAny<BotControlCommandRecord>(), null, ct)).ReturnsAsync(context);
        var discord = new Mock<IBotControlRuntimeResolver>();
        discord.Setup(item => item.ResolveAsync(It.IsAny<BotControlCommandRecord>(), context, ct)).ReturnsAsync(runtime);
        var player = new Mock<ILavaLinkService>(MockBehavior.Strict);
        player.Setup(item => item.PauseAsync(runtime.Message, runtime.Member, ct)).ReturnsAsync(new PlaybackControlResult(true, "paused"));
        player.Setup(item => item.SkipAsync(runtime.Message, runtime.Member, ct)).ReturnsAsync(new PlaybackControlResult(true, "skipped"));
        var results = new BotControlResultFactory();
        var dispatcher = new BotControlCommandDispatcher(null!, results, contexts.Object, player.Object, null!, null!,
            discord.Object, null!, null!, null!, null!, null!);
        var worker = new BotControlWorker(commands.Object, notifier.Object, dispatcher, Mock.Of<IBotControlDiscordResponseService>(),
            results, NullLogger<BotControlWorker>.Instance, recovery.Object);
        var running = worker.RunAsync(ct);

        try
        {
            await drained.Task.WaitAsync(ct);
            player.VerifyAll();
            commands.Verify(item => item.MarkDoneAsync(pause.CommandId, It.IsAny<string>(), ct), Times.Once);
            commands.Verify(item => item.MarkDoneAsync(skip.CommandId, It.IsAny<string>(), ct), Times.Once);
            Assert.False(settled.Task.IsCompleted);
            releaseOwner.SetResult(committed);
            Assert.Equal(committed, await settled.Task.WaitAsync(ct));
        }
        finally
        {
            await timeout.CancelAsync();
            await running;
        }
    }

    private static BotControlCommandRecord Command(string type) =>
        new(type, 123, 42, type, BotControlCommandState.Started, "{}", null, DateTimeOffset.UtcNow, null, null, null);
}
