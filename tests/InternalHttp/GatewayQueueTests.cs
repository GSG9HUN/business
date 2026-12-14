using System.Net;
using System.Text.Json;
using MelodiasMario.MobileGateway.Services.Playback;
using MelodiasMario.Playback.Contracts.QueueSnapshot.V1;
using MelodiasMario.Playback.Core.Queue.Models;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;
using static MelodiasMario.InternalHttp.IntegrationTests.MobileGatewayFixture;
using static MelodiasMario.InternalHttp.IntegrationTests.PlaylistQueueFixture;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class GatewayQueueTests
{
    private const string QueuePath = "/api/guilds/123/queue";

    [Fact]
    public async Task ReadSkipsCorruptAndForeignRowsAndPreservesHistoryWithoutRepair()
    {
        var fixture = new PlaylistQueueFixture();
        var captured = Row(1, "<@1>") with
        {
            RequestedByDisplayName = " Captured "
        };
        var legacy = Row(3, "<@!42>") with
        {
            State = QueueItemState.Starting
        };
        var foreign = Row(5, "<@123>", 456);
        var played = Row(4, " Legacy ") with
        {
            State = QueueItemState.Played,
            PlayedAtUtc = DateTimeOffset.UtcNow
        };
        fixture.Queue.Setup(queue => queue.GetQueuedItemsAsync(123, It.IsAny<CancellationToken>()))
            .ReturnsAsync([captured, Row(2) with { TrackIdentifier = "broken" }, legacy, foreign]);
        fixture.Queue.Setup(queue => queue.GetDisplayItemsAsync(123, It.IsAny<CancellationToken>()))
            .ReturnsAsync([legacy, played, Row(6, "<@42>"), foreign, Row(7, "<@99>")]);
        fixture.Names[42] = " Artist ";
        await using var playback = await fixture.StartPlaybackAsync();
        await using var gateway = await StartAsync(fixture.Identity, playback);
        using var http = Authorized(gateway);

        var json = await http.GetStringAsync(QueuePath);

        var result = JsonSerializer.Deserialize<QueueResponse>(json, JsonSerializerOptions.Web)!;
        Assert.Equal("123", result.GuildId);
        Assert.Equal(2, result.TrackCount);
        Assert.Equal([1, 2], result.Tracks.Select(track => track.Position));
        Assert.Equal(["1", "3"], result.Tracks.Select(track => track.QueueItemId));
        Assert.Equal(["Captured", "Artist"], result.Tracks.Select(track => track.RequestedBy));
        Assert.Equal("Queued", result.Tracks[1].State);
        Assert.Equal(["4", "3", "6", "7"], result.DisplayTracks.Select(track => track.QueueItemId));
        Assert.Equal(["Legacy", "Artist", "Artist", null], result.DisplayTracks.Select(track => track.RequestedBy));
        Assert.Equal("Played", result.DisplayTracks[0].State);
        Assert.Equal(played.PlayedAtUtc, result.DisplayTracks[0].CompletedAtUtc);
        Assert.Equal([42UL, 99UL], Assert.Single(fixture.NameLookups));
        Assert.Equal("<@!42>", legacy.RequestedBy);
        Assert.DoesNotContain(FirstTrack, json);
        Assert.DoesNotContain("trackIdentifier", json);
        fixture.Queue.VerifyAll();
    }

    [Fact]
    public async Task LargeQueueBatchesDistinctRequestersAndSuppressesUnresolvedMentions()
    {
        var fixture = new PlaylistQueueFixture();
        var rows = Enumerable.Range(1, 201).Select(id => Row(id, $"<@{id}>")).ToArray();
        fixture.Queue.Setup(queue => queue.GetQueuedItemsAsync(123, It.IsAny<CancellationToken>())).ReturnsAsync(rows);
        fixture.Queue.Setup(queue => queue.GetDisplayItemsAsync(123, It.IsAny<CancellationToken>())).ReturnsAsync(rows);
        fixture.Names[1] = "<@123>";
        await using var playback = await fixture.StartPlaybackAsync();
        await using var gateway = await StartAsync(fixture.Identity, playback);
        using var http = Authorized(gateway);

        var json = await http.GetStringAsync(QueuePath);

        var result = JsonSerializer.Deserialize<QueueResponse>(json, JsonSerializerOptions.Web)!;
        Assert.Equal(201, result.Tracks.Count);
        Assert.Equal(201, result.DisplayTracks.Count);
        Assert.All(result.Tracks.Concat(result.DisplayTracks), track => Assert.Null(track.RequestedBy));
        Assert.Collection(fixture.NameLookups,
            first => Assert.Equal(Enumerable.Range(1, 200).Select(id => (ulong)id), first),
            second => Assert.Equal([201UL], second));
    }

    [Fact]
    public async Task MalformedMentionAndCapturedNameNeedNoIdentityRequest()
    {
        await using var gateway = await StartAsync(_ => throw new InvalidOperationException("Unexpected lookup."));
        using var scope = gateway.Services.CreateScope();
        var resolver = scope.ServiceProvider.GetRequiredService<RequesterDisplayNameResolver>();

        Assert.Null(await resolver.ResolveAsync("<@!bad>", null, default));
        Assert.Equal("Name", await resolver.ResolveAsync("<@1>", " Name ", default));
    }

    [Fact]
    public async Task GatewayRejectsAnOwnerReplyContainingAnotherGuild()
    {
        await using var gateway = await StartAsync(request => request.RequestUri!.AbsolutePath switch
        {
            "/internal/v1/identity/guilds/access" => Reply(new { value = 0 }),
            "/internal/v1/playback/views/read/queue/123" => Reply(new { guildId = 123, data = new[] { Row(1, "private", 456) } }),
            _ => throw new InvalidOperationException("Unexpected request.")
        });
        using var http = Authorized(gateway);

        using var response = await http.GetAsync(QueuePath);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.True(response.Headers.CacheControl!.NoStore);
        Assert.Empty(await response.Content.ReadAsStringAsync());
    }
}
