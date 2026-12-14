using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MelodiasMario.Playlists.Core.Playlists.Models;
using Moq;
using Xunit;
using static MelodiasMario.InternalHttp.IntegrationTests.MobileGatewayFixture;
using static MelodiasMario.InternalHttp.IntegrationTests.PlaylistQueueFixture;
using GuildAccessStatus = MelodiasMario.MobileGateway.Clients.Models.GuildAccessStatus;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class GatewayPlaylistTests
{
    private const string CollectionPath = "/api/guilds/123/playlists";
    private const string PlaylistPath = "/api/playlists/17";
    private const string Artwork = "https://example.invalid/cover";

    [Theory]
    [InlineData("")]
    [InlineData("/from-queue")]
    public async Task DeniedCreationNeverContactsPlaybackOrPlaylists(string suffix)
    {
        await using var gateway = await StartAsync(request =>
        {
            Assert.Equal("/internal/v1/identity/guilds/access", request.RequestUri!.AbsolutePath);
            return Reply(new
            {
                value = GuildAccessStatus.Forbidden
            });
        });
        using var http = Authorized(gateway);

        using var response = await http.PostAsJsonAsync(CollectionPath + suffix, new
        {
            playlistName = "Mix",
            queueItemIds = new[] { "1" },
            trackUrls = new[] { TrackUrl }
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(PlaylistCreationStatus.AlreadyExists, "Playlist 'Mix' already exists.")]
    [InlineData(PlaylistCreationStatus.LimitReached, "Playlist limit reached.")]
    public async Task AtomicConflictPreservesMobileError(PlaylistCreationStatus status, string message)
    {
        var fixture = CreationFixture(status);
        await using var playlists = await fixture.StartPlaylistsAsync();
        await using var gateway = await StartAsync(fixture.Identity, playlists: playlists);
        using var http = Authorized(gateway);

        using var response = await http.PostAsJsonAsync(CollectionPath, new
        {
            playlistName = " Mix ",
            name = "Ignored"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(message, body.GetProperty("errorMessage").GetString());
        if (status == PlaylistCreationStatus.LimitReached)
        {
            Assert.Equal("PlaylistLimitReached", body.GetProperty("errorCode").GetString());
        }
        fixture.Catalog.VerifyAll();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task MissingPlaylistNameNeverFallsBackToName(string? playlistName)
    {
        await using var app = await StartAsync(request =>
        {
            Assert.Equal("/internal/v1/identity/guilds/access", request.RequestUri!.AbsolutePath);
            return Reply(new
            {
                value = GuildAccessStatus.Allowed
            });
        });
        using var http = Authorized(app);
        using var response = await http.PostAsJsonAsync(CollectionPath, new
        {
            playlistName,
            name = "Mix"
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateAndReadEmptyPlaylistPreserveLocationAndCustomArtwork()
    {
        var fixture = CreationFixture(PlaylistCreationStatus.Created);
        SetMetadata(fixture);
        fixture.Tracks.Setup(tracks => tracks.ReadAsync(123, new long[] { 17 }, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        await using var playlists = await fixture.StartPlaylistsAsync();
        await using var gateway = await StartAsync(fixture.Identity, playlists: playlists);
        using var http = Authorized(gateway);

        using var created = await http.PostAsJsonAsync(CollectionPath, new
        {
            playlistName = " Mix "
        });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(PlaylistPath, created.Headers.Location!.OriginalString);
        Assert.Equal("""{"id":"17","name":"Mix","songCount":0,"duration":0,"artworkUri":null}""",
            await created.Content.ReadAsStringAsync());
        var detail = await http.GetFromJsonAsync<JsonElement>(created.Headers.Location);
        Assert.Equal("17", detail.GetProperty("id").GetString());
        Assert.Equal("123", detail.GetProperty("guildId").GetString());
        Assert.Equal(Artwork, detail.GetProperty("artworkUri").GetString());
        Assert.Equal(0, detail.GetProperty("songCount").GetInt32());
        Assert.Empty(detail.GetProperty("tracks").EnumerateArray());
        fixture.Catalog.VerifyAll();
        fixture.Tracks.VerifyAll();
    }

    [Theory]
    [InlineData(Artwork, Artwork)]
    [InlineData(null, "https://img.invalid/first")]
    public async Task ListAndDetailAgreeOnCustomOrFirstPlayableCover(string? customCover, string expectedCover)
    {
        var fixture = new PlaylistQueueFixture();
        fixture.Catalog.Setup(catalog => catalog.GetByGuildAsync(123, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new PlaylistSummary(17, 123, "Mix", 3, customCover)]);
        fixture.Catalog.Setup(catalog => catalog.GetByIdAsync(17, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlaylistMetadata(17, 123, "Mix", customCover));
        fixture.Tracks.Setup(tracks => tracks.ReadAsync(123, new long[] { 17 }, It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new PlaylistTrack(3, 17, 3, "Queue", LaterTrack, TrackUrl),
                new PlaylistTrack(1, 17, 1, "Queue", "broken", TrackUrl),
                new PlaylistTrack(2, 17, 2, "Queue", FirstTrack, TrackUrl)
            ]);
        await using var playback = await fixture.StartPlaybackAsync();
        await using var playlists = await fixture.StartPlaylistsAsync();
        await using var gateway = await StartAsync(fixture.Identity, playback, playlists);
        using var http = Authorized(gateway);

        var list = await http.GetFromJsonAsync<JsonElement>(CollectionPath);
        var detail = await http.GetFromJsonAsync<JsonElement>(PlaylistPath);

        var summary = Assert.Single(list.EnumerateArray());
        foreach (var item in new[] { summary, detail })
        {
            Assert.Equal(expectedCover, item.GetProperty("artworkUri").GetString());
            Assert.Equal(3, item.GetProperty("songCount").GetInt32());
            Assert.Equal(30, item.GetProperty("duration").GetInt32());
        }
        Assert.Equal(["https://img.invalid/first", "https://img.invalid/later"],
            detail.GetProperty("tracks").EnumerateArray().Select(track => track.GetProperty("artworkUri").GetString()));
    }

    [Theory]
    [InlineData(false, HttpStatusCode.NotFound)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task MissingOrInaccessibleMetadataAllowsNeitherReadNorDelete(bool exists, HttpStatusCode expected)
    {
        var fixture = new PlaylistQueueFixture { OwnerMembership = false };
        fixture.Catalog.Setup(catalog => catalog.GetByIdAsync(17, It.IsAny<CancellationToken>()))
            .ReturnsAsync(exists ? new PlaylistMetadata(17, 123, "Private", null) : null);
        await using var playlists = await fixture.StartPlaylistsAsync();
        await using var gateway = await StartAsync(_ => throw new InvalidOperationException("Metadata denied."), playlists: playlists);
        using var http = Authorized(gateway);

        using var detail = await http.GetAsync(PlaylistPath);
        using var deletion = await http.DeleteAsync(PlaylistPath);

        Assert.Equal(expected, detail.StatusCode);
        Assert.Equal(expected, deletion.StatusCode);
        fixture.Catalog.Verify(catalog => catalog.GetByIdAsync(17, It.IsAny<CancellationToken>()), Times.Exactly(2));
        fixture.Catalog.VerifyNoOtherCalls();
        fixture.Tracks.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RevokedMembershipAfterMetadataPreventsTrackReadAndDeletion()
    {
        var fixture = new PlaylistQueueFixture { GatewayAccess = GuildAccessStatus.Forbidden };
        SetMetadata(fixture);
        await using var playlists = await fixture.StartPlaylistsAsync();
        await using var gateway = await StartAsync(fixture.Identity, playlists: playlists);
        using var http = Authorized(gateway);

        using var detail = await http.GetAsync(PlaylistPath);
        using var deletion = await http.DeleteAsync(PlaylistPath);

        Assert.Equal(HttpStatusCode.Forbidden, detail.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, deletion.StatusCode);
        fixture.Catalog.Verify(catalog => catalog.GetByIdAsync(17, It.IsAny<CancellationToken>()), Times.Exactly(2));
        fixture.Catalog.VerifyNoOtherCalls();
        fixture.Tracks.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task OwnerPremiumDenialAfterGatewayApprovalNeverCreatesPlaylist()
    {
        var fixture = new PlaylistQueueFixture { OwnerPremium = false };
        await using var playlists = await fixture.StartPlaylistsAsync();
        await using var gateway = await StartAsync(fixture.Identity, playlists: playlists);
        using var http = Authorized(gateway);

        using var response = await http.PostAsJsonAsync(CollectionPath, new
        {
            playlistName = "Mix"
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True(response.Headers.CacheControl!.NoStore);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("PremiumRequired", body.GetProperty("errorCode").GetString());
        fixture.Catalog.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DuplicateRenameAndInvalidArtworkOnlyAllowExplicitClearToWrite()
    {
        var fixture = new PlaylistQueueFixture();
        SetMetadata(fixture);
        fixture.Catalog.Setup(catalog => catalog.ExistsAsync(123, "Taken", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var target = new PlaylistMutationTarget(123, 17);
        fixture.Catalog.Setup(catalog => catalog.SetArtworkAsync(target, null, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        await using var playlists = await fixture.StartPlaylistsAsync();
        await using var gateway = await StartAsync(fixture.Identity, playlists: playlists);
        using var http = Authorized(gateway);

        using var duplicate = await http.PatchAsJsonAsync(PlaylistPath + "/rename", new
        {
            newName = " Taken "
        });
        using var invalid = await http.PatchAsJsonAsync(PlaylistPath + "/artwork", new
        {
            artworkUri = "ftp://example.invalid"
        });
        using var cleared = await http.PatchAsJsonAsync(PlaylistPath + "/artwork", new
        {
            artworkUri = (string?)null
        });

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, cleared.StatusCode);
        fixture.Catalog.Verify(catalog => catalog.SetArtworkAsync(target, null, It.IsAny<CancellationToken>()), Times.Once);
        fixture.Catalog.VerifyAll();
    }

    private static PlaylistQueueFixture CreationFixture(PlaylistCreationStatus status)
    {
        var fixture = new PlaylistQueueFixture();
        fixture.Catalog.Setup(catalog => catalog.ExistsAsync(123, "Mix", It.IsAny<CancellationToken>())).ReturnsAsync(false);
        fixture.Catalog.Setup(catalog => catalog.CreateEmptyAsync(123, "Mix", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlaylistCreationResult(status, "Mix", status == PlaylistCreationStatus.Created ? 17 : null));
        return fixture;
    }

    private static void SetMetadata(PlaylistQueueFixture fixture) =>
        fixture.Catalog.Setup(catalog => catalog.GetByIdAsync(17, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlaylistMetadata(17, 123, "Mix", Artwork));
}
