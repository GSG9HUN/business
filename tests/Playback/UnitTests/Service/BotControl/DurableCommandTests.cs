using System.Text.Json;
using MelodiasMario.Playback.Contracts.BotCommands.V1;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Host.Runtime.BotControl;
using MelodiasMario.Playback.Infrastructure.BotCommands;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.BotControl;

[Trait("Category", "Unit")]
public sealed class DurableCommandTests
{
    private static readonly BotControlCommandRecord Pause = new("id", 123, 42, "pause",
        BotControlCommandState.Started, null, null, DateTimeOffset.UtcNow, null, null, null);

    [Theory]
    [InlineData("unknown")]
    [InlineData("help")]
    [InlineData("stop")]
    [InlineData("leave")]
    public async Task UndispatchedTypesReturnStableFailure(string type)
    {
        var dispatcher = new BotControlCommandDispatcher(null!, new BotControlResultFactory(), null!, null!,
            null!, null!, null!, null!, null!, null!, null!, null!);
        var result = await dispatcher.DispatchAsync(Pause with
        {
            Type = type
        });
        Assert.False(result.Success);
        Assert.False(result.ShouldNotifyDiscord);
        Assert.Equal("UnsupportedCommandType", JsonDocument.Parse(result.ResultJson).RootElement.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task CrashDoesNotReplayStartedCommand()
    {
        using var lifetime = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var commands = new Mock<IBotControlCommandsRepository>(MockBehavior.Strict);
        commands.Setup(x => x.GetStartedAsync(lifetime.Token)).ReturnsAsync([Pause]);
        commands.Setup(x => x.MarkFailedAsync("id", It.IsAny<string>(), It.Is<string>(json => json.Contains("Interrupted")), lifetime.Token))
            .Callback(lifetime.Cancel).Returns(Task.CompletedTask);
        var dispatcher = new Mock<IBotControlCommandDispatcher>(MockBehavior.Strict);
        var worker = new BotControlWorker(commands.Object, null!, dispatcher.Object, null!, new BotControlResultFactory(),
            NullLogger<BotControlWorker>.Instance);
        await worker.RunAsync(lifetime.Token);
        commands.VerifyAll();
        dispatcher.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task FailedNotificationKeepsSuccessfulResult()
    {
        using var lifetime = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var token = lifetime.Token;
        var commands = new Mock<IBotControlCommandsRepository>(MockBehavior.Strict);
        commands.Setup(x => x.GetStartedAsync(token)).ReturnsAsync([]);
        commands.Setup(x => x.ClaimNextPendingAsync(token)).ReturnsAsync(Pause);
        string? stored = null;
        commands.Setup(x => x.MarkDoneAsync("id", It.IsAny<string>(), token))
            .Callback((string _, string json, CancellationToken _) =>
            {
                stored = json;
                lifetime.Cancel();
            }).Returns(Task.CompletedTask);
        var factory = new BotControlResultFactory();
        var result = factory.Success(Pause, "paused");
        var dispatcher = new Mock<IBotControlCommandDispatcher>();
        dispatcher.Setup(x => x.DispatchAsync(Pause, token)).ReturnsAsync(result);
        var discord = new Mock<IBotControlDiscordResponseService>();
        discord.Setup(x => x.TrySendAsync(result, token)).ThrowsAsync(new IOException());
        var notifier = new Mock<IBotControlCommandNotifier>();
        notifier.Setup(x => x.EnsureListeningAsync(token)).ThrowsAsync(new IOException());
        var worker = new BotControlWorker(commands.Object, notifier.Object, dispatcher.Object,
            discord.Object, factory, NullLogger<BotControlWorker>.Instance);
        await worker.RunAsync(token);
        using var document = JsonDocument.Parse(stored!);
        Assert.True(document.RootElement.GetProperty("success").GetBoolean());
        Assert.False(document.RootElement.GetProperty("discordNotificationSent").GetBoolean());
        discord.VerifyAll();
        dispatcher.Verify(x => x.DispatchAsync(Pause, token), Times.Once);
    }
}
