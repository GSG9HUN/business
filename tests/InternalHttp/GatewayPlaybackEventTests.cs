using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.MobileGateway.Public.Realtime.Listening;
using MelodiasMario.MobileGateway.Public.Realtime.Publishing.Interface;
using MelodiasMario.MobileGateway.Realtime;
using MelodiasMario.MobileGateway.Realtime.Listening;
using MelodiasMario.Playback.Contracts.BotCommands.V1;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class GatewayPlaybackEventTests
{
    private readonly Mock<IPlaybackCommandBridge> _feed = new(MockBehavior.Strict);
    private readonly Mock<IGuildRealtimePublisher> _guilds = new(MockBehavior.Strict);
    private readonly PlaybackCursor _cursor = new(123, 5);
    private int _snapshots;

    public GatewayPlaybackEventTests()
    {
        _guilds.Setup(publisher => publisher.CaptureAsync(
                123,
                It.IsAny<long>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<long>(),
                It.IsAny<long>()
            ))
            .ReturnsAsync(_ =>
            {
                _snapshots++;

                return Task.CompletedTask;
            });
    }

    [Fact]
    public async Task GapDiscardsARacingSnapshotAndReconnectPublishesEvenAtTheSameHead()
    {
        var next = QueueEvent(9);

        _feed.SetupSequence(x => x.PollAsync(123, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlaybackEventPage(123, 9, [next]))
            .ReturnsAsync(new PlaybackEventPage(123, 10, [next]));

        Page(null, 10);
        Page(10, 10);

        await using var playback = await StartFeedAsync();
        await using var gateway = await StartGatewayAsync(playback);
        await using var scope = gateway.Services.CreateAsyncScope();

        var consumer = scope.ServiceProvider.GetRequiredService<PlaybackEventConsumer>();

        Assert.True(await consumer.DrainAsync(_cursor, default));
        Assert.Equal(0, _snapshots);
        Assert.Equal(5, _cursor.Version);
        Assert.False(await consumer.DrainAsync(_cursor, default));
        Assert.Equal(1, _snapshots);
        Assert.Equal(10, _cursor.Version);
        Assert.False(await consumer.DrainAsync(_cursor, default));
        Assert.Equal(1, _snapshots);
        Assert.False(await consumer.DrainAsync(new PlaybackCursor(123, 10), default));
        Assert.Equal(2, _snapshots);
    }

    [Fact]
    public async Task FailedDeliveryRetriesTheSameVersionAndDeduplicatesByIdAndVersion()
    {
        var item = QueueEvent(6);
        Page(5, 7, item, QueueEvent(6), item with
        {
            Version = 7
        });
        Page(null, 7);
        _guilds.SetupSequence(x => x.PublishQueueAsync(123, "QueueCleared", It.IsAny<long>(), default))
            .ThrowsAsync(new IOException()).Returns(Task.CompletedTask);
        await using var playback = await StartFeedAsync();
        await using var gateway = await StartGatewayAsync(playback);
        await using var scope = gateway.Services.CreateAsyncScope();
        var consumer = scope.ServiceProvider.GetRequiredService<PlaybackEventConsumer>();

        await Assert.ThrowsAsync<IOException>(() => consumer.DrainAsync(_cursor, default));
        Assert.Equal(5, _cursor.Version);
        Assert.False(await consumer.DrainAsync(_cursor, default));
        Assert.Equal(7, _cursor.Version);
        _guilds.Verify(x => x.PublishQueueAsync(123, "QueueCleared", 6, default), Times.Exactly(2));
        _feed.Verify(x => x.PollAsync(123, 5, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task PartialPageSchedulesAnotherPollBeforePublishingASnapshot()
    {
        Page(5, 7, QueueEvent(6));
        Page(6, 7, QueueEvent(7));
        Page(null, 7);
        _guilds.Setup(x => x.PublishQueueAsync(123, "QueueCleared", It.IsAny<long>(), default)).Returns(Task.CompletedTask);
        await using var playback = await StartFeedAsync();
        await using var gateway = await StartGatewayAsync(playback);
        await using var scope = gateway.Services.CreateAsyncScope();
        var consumer = scope.ServiceProvider.GetRequiredService<PlaybackEventConsumer>();

        Assert.True(await consumer.DrainAsync(_cursor, default));
        Assert.Equal(6, _cursor.Version);
        Assert.Equal(0, _snapshots);
        Assert.False(await consumer.DrainAsync(_cursor, default));
        Assert.Equal(7, _cursor.Version);
        Assert.Equal(1, _snapshots);
        _guilds.Verify(x => x.PublishQueueAsync(123, "QueueCleared", It.IsAny<long>(), default), Times.Exactly(2));
    }

    [Theory]
    [InlineData(456, 6)]
    [InlineData(123, -1)]
    [InlineData(123, 6)]
    public async Task InvalidStreamOrForeignCommandDoesNotAdvanceTheCursor(ulong guildId, long head)
    {
        PlaybackEventEnvelope[] events = guildId == 123 && head >= 0
            ? [CommandEvent(6, "foreign", guildId: 456)] : [];
        _feed.Setup(x => x.PollAsync(123, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlaybackEventPage(guildId, head, events));
        await using var playback = await StartFeedAsync();
        await using var gateway = await StartGatewayAsync(playback);
        await using var scope = gateway.Services.CreateAsyncScope();
        var consumer = scope.ServiceProvider.GetRequiredService<PlaybackEventConsumer>();

        await Assert.ThrowsAsync<InvalidDataException>(() => consumer.DrainAsync(_cursor, default));
        Assert.Equal(5, _cursor.Version);
        Assert.Empty(_guilds.Invocations);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OnlyTheCommandOwnersGroupReceivesUpdatesUntilAccessIsRevoked(bool stillMember)
    {
        var access = new Mock<IGuildAccessRepository>(MockBehavior.Strict);
        access.SetupSequence(x => x.HasGuildAccessAsync(42, 123, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true).ReturnsAsync(stillMember);
        access.SetupSequence(x => x.IsPremiumAsync(123, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true).ReturnsAsync(false);
        var hub = new Mock<IHubContext<MobileUpdatesHub>>();
        var proxy = new Mock<IClientProxy>();
        hub.Setup(x => x.Clients.Group("guild:123:user:42")).Returns(proxy.Object);
        Page(5, 7, CommandEvent(6, "id"), CommandEvent(7, "revoked"));
        Page(null, 7);
        await using var identity = await IdentityOwnerFixture.StartAsync(access.Object);
        await using var playback = await StartFeedAsync();
        await using var gateway = await StartGatewayAsync(playback, identity, hub.Object);
        await using var scope = gateway.Services.CreateAsyncScope();
        var consumer = scope.ServiceProvider.GetRequiredService<PlaybackEventConsumer>();

        Assert.False(await consumer.DrainAsync(_cursor, default));

        Assert.Equal(7, _cursor.Version);
        Assert.Equal(new[] { "BotControlCommandSucceeded" },
            proxy.Invocations.Select(x => (string)x.Arguments[0]));
        foreach (var invocation in proxy.Invocations)
        {
            var payload = Assert.Single((object[])invocation.Arguments[1]);
            Assert.Equal("id", Assert.IsType<MelodiasMario.MobileGateway.Public.Realtime.Events.BotControlCommandEvent>(payload).CommandId);
        }
        access.Verify(x => x.HasGuildAccessAsync(42, 123, It.IsAny<CancellationToken>()), Times.Exactly(2));
        access.Verify(x => x.IsPremiumAsync(123, It.IsAny<CancellationToken>()), Times.Exactly(stillMember ? 2 : 1));
    }

    [Fact]
    public async Task MobileSocketReceivesItsOwnCommandsOncePerEvent()
    {
        var access = new Mock<IGuildAccessRepository>(MockBehavior.Strict);
        access.Setup(x => x.HasGuildAccessAsync(42, 123, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        access.Setup(x => x.HasGuildAccessAsync(43, 123, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        access.Setup(x => x.IsPremiumAsync(123, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var other = CommandEvent(6, "other", userId: 43);
        var updated = CommandEvent(8, "next") with
        {
            EventName = "BotControlCommandUpdated"
        };
        _feed.SetupSequence(x => x.PollAsync(123, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlaybackEventPage(123, 5, []))
            .ReturnsAsync(new PlaybackEventPage(123, 9, []));
        // A later command makes a duplicate generic update observable without waiting for silence.
        Page(5, 9, other, CommandEvent(7, "id"), updated, CommandEvent(9, "last"));
        Page(9, 9);
        await using var identity = await IdentityOwnerFixture.StartAsync(access.Object);
        await using var playback = await StartFeedAsync();
        await using var gateway = await StartGatewayAsync(playback, identity);

        var messages = await MobileHubFixture.ReceiveGuildEventsAsync(gateway, 3);

        string[] targets =
        [
            "BotControlCommandSucceeded", "BotControlCommandUpdated", "BotControlCommandSucceeded"
        ];
        Assert.Equal(targets, messages.Select(message => message.Target));
        Assert.Equal(new[] { "id", "next", "last" },
            messages.Select(message => message.Payload.GetProperty("commandId").GetString()));
        const string expected = """{"commandId":"id","guildId":"123","userId":"42","type":"pause","state":"Done","errorMessage":null,"resultJson":"{}","createdAtUtc":"1970-01-01T00:00:00+00:00","claimedAtUtc":null,"completedAtUtc":null,"eventName":"BotControlCommandSucceeded"}""";
        Assert.Equal(expected, messages[0].Payload.GetRawText());
        access.Verify(x => x.HasGuildAccessAsync(43, 123, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static PlaybackEventEnvelope CommandEvent(long version, string id, ulong guildId = 123, ulong userId = 42)
    {
        var command = new BotCommandContract(id, guildId, userId, "pause", "Done", null,
            DateTimeOffset.UnixEpoch, null, null, "{}");

        return new PlaybackEventEnvelope(
            EventId: Guid.NewGuid(),
            Version: version,
            Channel: "bot_control_command_updates",
            EventName: "BotControlCommandSucceeded",
            Command: command,
            PayloadJson: null,
            StreamVersion: null
        );
    }

    private static PlaybackEventEnvelope QueueEvent(long version) {
        return new PlaybackEventEnvelope(
            EventId: Guid.NewGuid(),
            Version: version,
            Channel: "queue_updates",
            EventName: "QueueCleared",
            Command: null,
            PayloadJson: null,
            StreamVersion: version
        );
    }

    private void Page(long? after, long head, params PlaybackEventEnvelope[] events) =>
        _feed.Setup(x => x.PollAsync(123, after, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlaybackEventPage(123, head, events));

    private Task<WebApplication> StartFeedAsync() =>
        PlaybackCommandFixture.StartAsync(builder => builder.Services.AddSingleton(_feed.Object));

    private Task<WebApplication> StartGatewayAsync(WebApplication playback, WebApplication? identity = null,
        IHubContext<MobileUpdatesHub>? hub = null) =>
        MobileGatewayFixture.StartAsync(_ => throw new InvalidOperationException("Unexpected owner request."),
            playback, identity: identity, configureServices: services =>
            {
                services.AddSingleton(_guilds.Object);
                if (hub is not null)
                {
                    services.AddSingleton(hub);
                }
            });
}
