using MelodiasMario.MobileGateway.Public.Realtime;
using MelodiasMario.MobileGateway.Public.Realtime.Events;
using MelodiasMario.MobileGateway.Public.Realtime.Listening;
using MelodiasMario.MobileGateway.Realtime.Publishing;
using MelodiasMario.Playback.Contracts.BotCommands.V1;
using MelodiasMario.Playback.Contracts.QueueSnapshot.V1;
using Microsoft.AspNetCore.SignalR.Protocol;
using Xunit;
using Xunit.Abstractions;
using static MelodiasMario.InternalHttp.IntegrationTests.MobileGatewayFixture;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class QueueDeliveryTests(ITestOutputHelper log)
{
    private static QueueTrackResponse Row(int id) =>
        new(id, "Same song", "Artist", 184, "https://music.invalid/track", null, "listener")
        {
            QueueItemId = id.ToString()
        };

    private static QueueSnapshotEvent Frame(QueueTrackResponse[] rows, long revision, string name = "QueueItemMoved") =>
        new("123", name, DateTimeOffset.UnixEpoch, new QueueResponse("123", rows.Length, rows)
        {
            DisplayTracks = [Row(99) with { State = "Played" }, .. rows]
        }, revision * 3, StreamVersion: revision);

    [Theory]
    [InlineData("QueueItemsAdded")]
    [InlineData("QueueItemRemoved")]
    [InlineData("QueueItemMoved")]
    public void ComparesBothJsonFramesAndPreservesOccurrences(string operation)
    {
        var rows = Enumerable.Range(1, 20).Select(Row).ToArray();
        var previous = Frame(rows, 5);
        var changed = operation switch
        {
            "QueueItemsAdded" => rows.Append(Row(21)).ToArray(),
            "QueueItemRemoved" => rows.Skip(1).ToArray(),
            _ => rows.Reverse().Select((row, i) => row with { Position = i + 1 }).ToArray()
        };
        var current = Frame(changed, 6, operation);
        var delta = Assert.IsType<QueueDeltaEvent>(QueueDeltaBuilder.Select(previous, current));

        Assert.Equal(changed.Select(x => x.QueueItemId), delta.Tracks.Order);
        Assert.Equal(current.Snapshot.DisplayTracks.Select(x => x.QueueItemId), delta.DisplayTracks.Order);
        Assert.Equal(operation == "QueueItemsAdded" ? 1 : 0, delta.Tracks.Upserts.Count);
        Assert.Equal(operation, delta.EventName);

        var protocol = new JsonHubProtocol();
        var full = protocol.GetMessageBytes(new InvocationMessage("QueueSnapshotChanged", [current])).Length;
        var revision = new QueueRevisionEvent(delta.GuildId, delta.StreamVersion);

        var incremental = protocol.GetMessageBytes(
            new InvocationMessage("QueueDelta", [delta])).Length + protocol.GetMessageBytes(new InvocationMessage("QueueRevision", [revision]
            )).Length;
        log.WriteLine($"{operation} full={full} delta={incremental}");

        Assert.True(incremental < full);
    }

    [Fact]
    public void RejectsWrongRevisionsUnstableKeysAndLargerChanges()
    {
        var previous = Frame([Row(1), Row(2)], 5);
        var current = Frame([Row(2), Row(1)], 6);

        Assert.Null(QueueDeltaBuilder.Select(previous with
        {
            StreamVersion = null
        }, current));
        Assert.Null(QueueDeltaBuilder.Select(previous, current with
        {
            StreamVersion = 7
        }));
        Assert.Null(QueueDeltaBuilder.Select(previous, current with
        {
            EventName = "QueueShuffled"
        }));
        Assert.Null(QueueDeltaBuilder.Select(previous, Frame([Row(2), Row(2)], 6)));
        Assert.Null(QueueDeltaBuilder.Select(previous, Frame([Row(1) with { QueueItemId = null }], 6)));

        var many = Frame(Enumerable.Range(1, 200).Select(Row).ToArray(), 6, "QueueItemsAdded");
        Assert.Null(QueueDeltaBuilder.Select(Frame([], 5), many));
    }

    [Fact]
    public void OldSendsCannotSeedNewSubscriptionsOrAcknowledgeTheirPendingRequests()
    {
        var registry = new PlaybackSubscriptions();

        registry.Join(123, "a", 0, 7, [RealtimeTopic.Queue, RealtimeTopic.Playback]);
        registry.Join(123, "b", 0, 7, [RealtimeTopic.Queue]);

        var old = registry.QueueRecipients(123);
        var first = registry.BeginCapture(123, false);

        registry.UpdateTopics(123, "a", [RealtimeTopic.Playback]);
        registry.UpdateTopics(123, "a", [RealtimeTopic.Playback, RealtimeTopic.Queue]);
        old["a"].Published = Frame([Row(1)], 5);
        first.Complete();

        var second = registry.BeginCapture(123, false);

        Assert.Null(registry.QueueRecipients(123)["a"].Published);
        Assert.Same(old["b"], registry.QueueRecipients(123)["b"]);
        Assert.Equal("a", Assert.Single(second.Audience[RealtimeTopic.Queue]).Id);

        registry.RequestSnapshot(123, RealtimeTopic.Queue, "b");
        second.Complete();

        var third = registry.BeginCapture(123, false);
        Assert.Equal("b", Assert.Single(Assert.Single(third.Audience).Value).Id);

        registry.Leave("a");
        Assert.False(registry.IsCurrent(123, "a", old["a"]));
    }

    [Theory]
    [InlineData("QueueItemsAdded", "QueueDelta")]
    [InlineData("QueueItemRemoved", "QueueDelta")]
    [InlineData("QueueItemMoved", "QueueDelta")]
    [InlineData("QueueShuffled", "QueueSnapshotChanged")]
    public async Task QueuedOperationsUseOneProjectionPerRevision(string operation, string callback)
    {
        var reads = 0;
        var polls = 0;
        var change = new PlaybackEventEnvelope(Guid.NewGuid(), 8, "queue_updates", operation,
            null, PayloadJson: null, StreamVersion: 4);
        await using var app = await StartAsync(request => request.RequestUri!.AbsolutePath switch
        {
            "/internal/v1/identity/guilds/access" => Reply(new { value = 0 }),
            "/internal/v1/playback/events" => Interlocked.Increment(ref polls) switch
            {
                <= 3 => Reply(new PlaybackEventPage(123, 7, [], QueueVersion: 3)),
                4 => Reply(new PlaybackEventPage(123, 8, [change], QueueVersion: 4)),
                _ => Reply(new PlaybackEventPage(123, 8, [], QueueVersion: 4))
            },
            "/internal/v1/playback/views/read/queue/123" or "/internal/v1/playback/views/read/display/123" => Rows(),
            "/internal/v1/playback/views/read/tracks" => Metadata(),
            _ => throw new InvalidOperationException("Unexpected queue owner request.")
        });

        HttpResponseMessage Rows()
        {
            Interlocked.Increment(ref reads);
            var data = Enumerable.Range(1, 10).Select(i => new
            {
                id = polls <= 3 ? i : 11 - i,
                guildId = 123,
                position = i,
                trackIdentifier = "same"
            });
            return Reply(new
            {
                guildId = 123,
                data
            });
        }

        HttpResponseMessage Metadata()
        {
            Interlocked.Increment(ref reads);
            var data = new[] { new { title = "Song", author = "Singer", uri = "https://music.invalid/track" } };
            return Reply(new
            {
                guildId = 123,
                data
            });
        }

        var expectedMessageCount = callback == "QueueDelta" ? 3 : 2;

        var messages = await MobileHubFixture.ReceiveGuildEventsAsync(app, expectedMessageCount, "Queue", "Queue,Commands");
        Assert.Equal("QueueSnapshotChanged", messages[0].Target);
        Assert.Equal(callback, messages[1].Target);
        Assert.Equal(operation, messages[1].Payload.GetProperty("eventName").GetString());
        Assert.Equal(4, messages[1].Payload.GetProperty("streamVersion").GetInt64());

        if (callback == "QueueDelta")
        {
            Assert.Equal("10", messages[1].Payload.GetProperty("tracks").GetProperty("order")[0].GetString());

            Assert.Equal("QueueRevision", messages[2].Target);

            Assert.Equal("123", messages[2].Payload.GetProperty("guildId").GetString());

            Assert.Equal(4L, messages[2].Payload.GetProperty("streamVersion").GetInt64());
        }

        log.WriteLine($"{operation} projection reads={reads} event polls={polls} mobile REST=0");

        Assert.Equal(6, reads);
    }

    [Fact]
    public async Task RecoveryReusesTheSocketAndOnlyReadsTheRequestedQueue()
    {
        var reads = 0;
        var polls = 0;
        await using var app = await StartAsync(request => request.RequestUri!.AbsolutePath switch
        {
            "/internal/v1/identity/guilds/access" => Reply(new { value = 0 }),
            "/internal/v1/playback/events" => Page(),
            "/internal/v1/playback/views/read/queue/123" or "/internal/v1/playback/views/read/display/123" => Rows(),
            _ => throw new InvalidOperationException("Unexpected owner request.")
        });

        HttpResponseMessage Page()
        {
            Interlocked.Increment(ref polls);
            return Reply(new PlaybackEventPage(123, 7, [], QueueVersion: 3));
        }

        HttpResponseMessage Rows()
        {
            Interlocked.Increment(ref reads);
            return Reply(new
            {
                guildId = 123,
                data = Array.Empty<object>()
            });
        }

        var messages = await MobileHubFixture.ReceiveGuildEventsAsync(app, 3, "Queue,Settings", recoverAfterFirst: "Queue");

        Assert.Equal(new[] { "QueueSnapshotChanged", "ServerSettingsChanged", "QueueSnapshotChanged" }, messages.Select(x => x.Target));
        Assert.Equal(3, messages.Last().Payload.GetProperty("streamVersion").GetInt64());
        Assert.True(messages.Last().Payload.GetProperty("reset").GetBoolean());

        log.WriteLine($"Queue recovery: projection reads={reads} event polls={polls} mobile REST=0");

        Assert.Equal(4, reads);
    }
}
