using System.Security.Claims;
using API.Handlers.Playlists;
using API.Requests.Playlists;
using API.Responses.Playlists;
using DC_bot.Interface.Service.Persistence.Guilds;
using DC_bot.Interface.Service.Persistence.MobileApps;
using MelodiasMario.Playback.Core.PlaylistIntegration;
using MelodiasMario.Playback.Core.PlaylistIntegration.UseCases;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace DC_bot_tests.UnitTests.API;

[Trait("Category", "Unit")]
public sealed class QueuePlaylistSnapshotTests
{
    private const string Url = "https://example.org/song";
    private readonly Mock<IQueueSnapshotReader> _reader = new(MockBehavior.Strict);
    private readonly Mock<IPlaylistClient> _client = new(MockBehavior.Strict);

    [Fact]
    public async Task MobileSavePreservesRequestOrderAndRepeatedUrls()
    {
        SetupReader([new(123, 1, "one", Url, 20, "later"), new(123, 2, "two", Url, 10, "first")]);
        _client.Setup(item => item.CreateAsync(It.IsAny<QueueSnapshot>(), CancellationToken.None))
            .ReturnsAsync(new SnapshotSaveResult(19, null));

        var result = await SaveAsync(["2", "1"], [Url, Url]);

        Assert.Equal(201, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        var summary = Assert.IsType<PlaylistSummaryResponse>(Assert.IsAssignableFrom<IValueHttpResult>(result).Value);
        Assert.Equal(new PlaylistSummaryResponse("19", "Mix", 2, 30, "first"), summary);
        var snapshot = Assert.IsType<QueueSnapshot>(Assert.Single(_client.Invocations).Arguments[0]);
        Assert.Equal("retry-key", snapshot.RequestId);
        Assert.Equal(42UL, snapshot.UserId);
        Assert.Equal(new long[] { 2, 1 }, snapshot.Tracks.Select(track => track.OccurrenceId));
    }

    [Fact]
    public async Task MissingForeignDuplicateAndChangedOccurrencesNeverWrite()
    {
        var duplicate = await SaveAsync(["1", "01"], [Url, Url]);
        Assert.Equal(400, Assert.IsAssignableFrom<IStatusCodeHttpResult>(duplicate).StatusCode);
        _reader.VerifyNoOtherCalls();

        foreach (var rows in new QueueOccurrence[][]
        {
            [],
            [new(456, 1, "one", Url, 0, null)],
            [new(123, 1, "one", "https://example.org/changed", 0, null)]
        })
        {
            SetupReader(rows);
            var result = await SaveAsync(["1"], [Url]);
            Assert.Equal(400, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        }

        _client.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UnauthorizedRequestNeverCapturesAndConflictingRetryReturns409()
    {
        var denied = await SaveAsync(["1"], [Url], false);
        Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.ForbidHttpResult>(denied);
        _reader.VerifyNoOtherCalls();
        SetupReader([new(123, 1, "one", Url, 10, null)]);
        _client.Setup(item => item.CreateAsync(It.IsAny<QueueSnapshot>(), CancellationToken.None))
            .ReturnsAsync(new SnapshotSaveResult(null, "IdempotencyConflict"));
        var result = await SaveAsync(["1"], [Url]);
        Assert.Equal(409, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
    }

    private void SetupReader(QueueOccurrence[] rows)
    {
        _reader.Setup(item => item.ReadAsync(123, It.IsAny<IReadOnlyCollection<long>>(), CancellationToken.None))
            .ReturnsAsync(rows);
    }

    private async Task<IResult> SaveAsync(string[] ids, string[] urls, bool allowed = true)
    {
        var users = new Mock<IMobileAppUserRepository>();
        users.Setup(item => item.HasGuildAccessAsync(42, 123, CancellationToken.None)).ReturnsAsync(allowed);
        var guilds = new Mock<IGuildDataRepository>();
        guilds.Setup(item => item.IsPremiumAsync(123, CancellationToken.None)).ReturnsAsync(true);
        using var services = new ServiceCollection().AddSingleton(guilds.Object).BuildServiceProvider();
        var context = new DefaultHttpContext
        {
            RequestServices = services,
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "42")], "test"))
        };
        context.Items["guildId"] = 123UL;
        context.Request.Headers["Idempotency-Key"] = "retry-key";
        var request = new CreateQueuePlaylistRequest { PlaylistName = " Mix ", QueueItemIds = ids, TrackUrls = urls };

        return await QueuePlaylistHandlers.CreateAsync(context, request, users.Object,
            new CreatePlaylistFromQueueUseCase(_reader.Object, _client.Object), CancellationToken.None);
    }
}
