using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playlists.Core.Playlists.Models;
using Moq;
using Xunit;
using static MelodiasMario.InternalHttp.IntegrationTests.MobileGatewayFixture;
using static MelodiasMario.InternalHttp.IntegrationTests.PlaylistQueueFixture;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class GatewayQueuePlaylistTests
{
    private const string SavePath = "/api/guilds/123/playlists/from-queue";
    private const string RequestKey = "retry-key";

    [Fact]
    public async Task RepeatedUrlsKeepOccurrenceOrderFirstCoverAndDelegatedActor()
    {
        var fixture = new PlaylistQueueFixture();
        fixture.Queue.Setup(queue => queue.GetSnapshotItemsAsync(123, new long[] { 2, 1 }, It.IsAny<CancellationToken>()))
            .ReturnsAsync([Row(1) with { TrackIdentifier = LaterTrack }, Row(2)]);
        fixture.Snapshots.Setup(repository => repository.CreateAsync(
            It.IsAny<PlaylistSnapshot>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SnapshotResult(19, null));
        await using var playback = await fixture.StartPlaybackAsync();
        await using var playlists = await fixture.StartPlaylistsAsync();
        await using var gateway = await StartAsync(fixture.Identity, playback, playlists);
        using var http = Authorized(gateway);
        http.DefaultRequestHeaders.Add("Idempotency-Key", RequestKey);

        using var response = await SaveAsync(http, ["2", "1"], [TrackUrl, TrackUrl]);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/playlists/19", response.Headers.Location!.OriginalString);
        Assert.Equal(RequestKey, Assert.Single(response.Headers.GetValues("Idempotency-Key")));
        var summary = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("19", summary.GetProperty("id").GetString());
        Assert.Equal("Mix", summary.GetProperty("name").GetString());
        Assert.Equal(2, summary.GetProperty("songCount").GetInt32());
        Assert.Equal(30, summary.GetProperty("duration").GetInt32());
        Assert.Equal("https://img.invalid/first", summary.GetProperty("artworkUri").GetString());
        var snapshot = Assert.IsType<PlaylistSnapshot>(Assert.Single(fixture.Snapshots.Invocations).Arguments[0]);
        Assert.Equal(RequestKey, snapshot.RequestId);
        Assert.Equal(42UL, snapshot.UserId);
        Assert.Equal(123UL, snapshot.GuildId);
        Assert.Equal("Mix", snapshot.Name);
        Assert.Collection(snapshot.Tracks,
            first => Assert.Equal(new SnapshotTrack(2, FirstTrack, TrackUrl), first),
            second => Assert.Equal(new SnapshotTrack(1, LaterTrack, TrackUrl), second));
    }

    [Fact]
    public async Task NumericallyDuplicateIdsNeverReadOrSave()
    {
        var fixture = new PlaylistQueueFixture();
        await using var playback = await fixture.StartPlaybackAsync();
        await using var gateway = await StartAsync(fixture.Identity, playback);
        using var http = Authorized(gateway);

        using var response = await SaveAsync(http, ["1", "01"], [TrackUrl, TrackUrl]);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("""{"errorCode":"InvalidQueueSnapshot"}""", await response.Content.ReadAsStringAsync());
        fixture.Queue.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null, TrackUrl, "QueueSnapshotUnavailable")]
    [InlineData(456, TrackUrl, "QueueSnapshotUnavailable")]
    [InlineData(123, "https://example.invalid/changed", "InvalidSnapshotTrack")]
    public async Task UnavailableForeignOrChangedOccurrencesNeverReachPlaylists(int? guild, string url, string errorCode)
    {
        var fixture = new PlaylistQueueFixture();
        QueueItemRecord[] rows = guild is int id ? [Row(1, guildId: (ulong)id)] : [];
        fixture.Queue.Setup(queue => queue.GetSnapshotItemsAsync(123, new long[] { 1 }, It.IsAny<CancellationToken>()))
            .ReturnsAsync(rows);
        await using var playback = await fixture.StartPlaybackAsync();
        await using var gateway = await StartAsync(fixture.Identity, playback);
        using var http = Authorized(gateway);

        using var response = await SaveAsync(http, ["1"], [url]);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(errorCode, body.GetProperty("errorCode").GetString());
        if (errorCode == "InvalidSnapshotTrack")
        {
            Assert.Equal(1, body.GetProperty("trackNumber").GetInt32());
        }
        fixture.Queue.VerifyAll();
    }

    [Fact]
    public async Task ConflictingRetryReturnsConflictWithoutResubmitting()
    {
        var fixture = new PlaylistQueueFixture();
        fixture.Queue.Setup(queue => queue.GetSnapshotItemsAsync(123, new long[] { 1 }, It.IsAny<CancellationToken>()))
            .ReturnsAsync([Row(1)]);
        fixture.Snapshots.Setup(repository => repository.CreateAsync(
            It.Is<PlaylistSnapshot>(snapshot => snapshot.RequestId == RequestKey), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SnapshotResult(null, "IdempotencyConflict"));
        await using var playback = await fixture.StartPlaybackAsync();
        await using var playlists = await fixture.StartPlaylistsAsync();
        await using var gateway = await StartAsync(fixture.Identity, playback, playlists);
        using var http = Authorized(gateway);
        http.DefaultRequestHeaders.Add("Idempotency-Key", RequestKey);

        using var response = await SaveAsync(http, ["1"], [TrackUrl]);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("""{"errorCode":"IdempotencyConflict"}""", await response.Content.ReadAsStringAsync());
        Assert.Single(fixture.Snapshots.Invocations);
    }

    private static Task<HttpResponseMessage> SaveAsync(HttpClient http, string[] ids, string[] urls) =>
        http.PostAsJsonAsync(SavePath, new
        {
            playlistName = " Mix ",
            queueItemIds = ids,
            trackUrls = urls
        });
}
