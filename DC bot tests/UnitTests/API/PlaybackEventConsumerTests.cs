using System.Text.Json;
using API.Realtime;
using API.Realtime.Listening;
using API.Realtime.Publishing;
using API.Realtime.Publishing.Interface;
using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using MelodiasMario.Playback.Contracts.BotCommands.V1;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DC_bot_tests.UnitTests.API;

[Trait("Category", "Unit")]
public sealed class PlaybackEventConsumerTests
{
    private readonly Mock<IPlaybackCommandBridge> _bridge = new(MockBehavior.Strict);
    private readonly Mock<IGuildRealtimePublisher> _publisher = new(MockBehavior.Strict);
    private readonly PlaybackCursor _cursor = new(123, 5);
    private int _snapshots;

    public PlaybackEventConsumerTests()
    {
        _publisher.Setup(x => x.CaptureAsync(123, default)).ReturnsAsync((CancellationToken _) =>
        {
            _snapshots++;
            return Task.CompletedTask;
        });
    }

    private PlaybackEventConsumer Consumer => new(_bridge.Object, _publisher.Object, null!);

    [Fact]
    public async Task ReconnectAndRetentionGapDiscardRacingSnapshot()
    {
        var next = new PlaybackEventEnvelope(Guid.NewGuid(), 9, "queue_updates", "QueueCleared", null);
        _bridge.SetupSequence(x => x.PollAsync(123, 5, default))
            .ReturnsAsync(new PlaybackEventPage(123, 9, [next]))
            .ReturnsAsync(new PlaybackEventPage(123, 10, [next]));
        _bridge.Setup(x => x.PollAsync(123, null, default)).ReturnsAsync(new PlaybackEventPage(123, 10, []));
        Assert.True(await Consumer.DrainAsync(_cursor, default));
        Assert.Equal(0, _snapshots);
        Assert.Equal(5, _cursor.Version);
        Assert.False(await Consumer.DrainAsync(_cursor, default));
        Assert.Equal(1, _snapshots);
        Assert.Equal(10, _cursor.Version);
        _bridge.Setup(x => x.PollAsync(123, 10, default)).ReturnsAsync(new PlaybackEventPage(123, 10, []));
        Assert.False(await Consumer.DrainAsync(_cursor, default));
        Assert.Equal(1, _snapshots);
        Assert.False(await Consumer.DrainAsync(new PlaybackCursor(123, 10), default));
        Assert.Equal(2, _snapshots);
    }

    [Fact]
    public async Task FanoutFailureRetriesSameVersionAndDeduplicatesByIdAndVersion()
    {
        var item = new PlaybackEventEnvelope(Guid.NewGuid(), 6, "queue_updates", "QueueCleared", null);
        _bridge.Setup(x => x.PollAsync(123, 5, default)).ReturnsAsync(new PlaybackEventPage(123, 7,
            [item, item with { EventId = Guid.NewGuid() }, item with { Version = 7 }]));
        _bridge.Setup(x => x.PollAsync(123, null, default)).ReturnsAsync(new PlaybackEventPage(123, 7, []));
        _publisher.SetupSequence(x => x.PublishQueueAsync(123, "QueueCleared", default))
            .ThrowsAsync(new IOException()).Returns(Task.CompletedTask);
        await Assert.ThrowsAsync<IOException>(() => Consumer.DrainAsync(_cursor, default));
        Assert.Equal(5, _cursor.Version);
        Assert.False(await Consumer.DrainAsync(_cursor, default));
        Assert.Equal(7, _cursor.Version);
        _publisher.Verify(x => x.PublishQueueAsync(123, "QueueCleared", default), Times.Exactly(2));
    }

    [Fact]
    public async Task CommandFanoutRechecksAccessAndPreservesWirePayload()
    {
        var access = new Mock<ICheckGuildAccessUseCase>();
        access.SetupSequence(x => x.ExecuteAsync(42, 123, default))
            .ReturnsAsync(GuildAccessStatus.Allowed).ReturnsAsync(GuildAccessStatus.Forbidden);
        var hub = new Mock<IHubContext<MobileUpdatesHub>>();
        var proxy = new Mock<IClientProxy>();
        hub.Setup(x => x.Clients.Group("guild:123:user:42")).Returns(proxy.Object);
        var publisher = new BotControlRealtimePublisher(hub.Object, access.Object, NullLogger<BotControlRealtimePublisher>.Instance);
        var command = new BotControlCommandRecord("id", 123, 42, "pause", BotControlCommandState.Done,
            "private", null, DateTimeOffset.UnixEpoch, null, null, "{}");
        await publisher.PublishCommandAsync(command, "BotControlCommandSucceeded");
        await publisher.PublishCommandAsync(command, "BotControlCommandSucceeded");
        Assert.Equal(new[] { "BotControlCommandSucceeded", "BotControlCommandUpdated" },
            proxy.Invocations.Select(x => (string)x.Arguments[0]));
        var payload = Assert.Single((object[])proxy.Invocations[0].Arguments[1]);
        Assert.Equal("""{"commandId":"id","guildId":"123","userId":"42","type":"pause","state":"Done","errorMessage":null,"resultJson":"{}","createdAtUtc":"1970-01-01T00:00:00+00:00","claimedAtUtc":null,"completedAtUtc":null}""",
            JsonSerializer.Serialize(payload, JsonSerializerOptions.Web));
    }
}
