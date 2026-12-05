using System.Security.Claims;
using System.Text.Json;
using API.Handlers.Playlists;
using API.Requests.Playlists;
using API.Responses.Playlists;
using DC_bot.Interface.Service.Persistence.Guilds;
using DC_bot.Interface.Service.Persistence.MobileApps;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace DC_bot_tests.UnitTests.API;

/// <summary>
/// Protects the existing mobile playlist creation authorization and response contract.
/// </summary>
[Trait("Category", "Unit")]
public sealed class PlaylistCreationTests
{
    private const ulong GuildId = 123;
    private const ulong UserId = 42;

    [Fact]
    public async Task CreateAsync_NoMembership_DoesNotReadOrCreatePlaylists()
    {
        var mobileAppUserRepository = new Mock<IMobileAppUserRepository>(MockBehavior.Strict);
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);

        mobileAppUserRepository.Setup(item => item.HasGuildAccessAsync(UserId, GuildId, CancellationToken.None))
            .ReturnsAsync(false);

        var context = CreateContext();
        var createPlaylistUseCase = new CreatePlaylistUseCase(playlistRepository.Object);

        var result = await PlaylistHandlers.CreateAsync(
            context,
            new CreatePlaylistRequest { Name = "Mix" },
            mobileAppUserRepository.Object,
            createPlaylistUseCase,
            CancellationToken.None);

        Assert.IsType<ForbidHttpResult>(result);
        playlistRepository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(PlaylistCreationStatus.AlreadyExists, "Playlist 'Mix' already exists.")]
    [InlineData(PlaylistCreationStatus.LimitReached, "Playlist limit reached.")]
    public async Task CreateAsync_AtomicCreationConflict_PreservesResponse(
        PlaylistCreationStatus status,
        string expectedMessage)
    {
        var mobileAppUserRepository = new Mock<IMobileAppUserRepository>(MockBehavior.Strict);
        var guildDataRepository = new Mock<IGuildDataRepository>(MockBehavior.Strict);
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);

        mobileAppUserRepository.Setup(item => item.HasGuildAccessAsync(UserId, GuildId, CancellationToken.None))
            .ReturnsAsync(true);
        guildDataRepository.Setup(item => item.IsPremiumAsync(GuildId, CancellationToken.None))
            .ReturnsAsync(true);
        playlistRepository.Setup(item => item.ExistsAsync(GuildId, "Mix", CancellationToken.None))
            .ReturnsAsync(false);
        playlistRepository.Setup(item => item.CreateEmptyAsync(GuildId, "Mix", CancellationToken.None))
            .ReturnsAsync(new PlaylistCreationResult(status, "Mix", null));

        using var services = new ServiceCollection()
            .AddSingleton(guildDataRepository.Object)
            .BuildServiceProvider();

        var context = CreateContext();
        context.RequestServices = services;

        var createPlaylistUseCase = new CreatePlaylistUseCase(playlistRepository.Object);

        var result = await PlaylistHandlers.CreateAsync(
            context,
            new CreatePlaylistRequest { PlaylistName = " Mix " },
            mobileAppUserRepository.Object,
            createPlaylistUseCase,
            CancellationToken.None);

        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var payload = JsonSerializer.SerializeToElement(valueResult.Value);

        Assert.Equal(409, statusResult.StatusCode);
        Assert.Equal(expectedMessage, payload.GetProperty("ErrorMessage").GetString());

        if (status == PlaylistCreationStatus.LimitReached)
        {
            Assert.Equal("PlaylistLimitReached", payload.GetProperty("ErrorCode").GetString());
        }
    }

    [Fact]
    public async Task CreateAsync_ValidName_PreservesCreatedResponseAndLocation()
    {
        var mobileAppUserRepository = new Mock<IMobileAppUserRepository>(MockBehavior.Strict);
        var guildDataRepository = new Mock<IGuildDataRepository>(MockBehavior.Strict);
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);

        mobileAppUserRepository.Setup(item => item.HasGuildAccessAsync(UserId, GuildId, CancellationToken.None))
            .ReturnsAsync(true);
        guildDataRepository.Setup(item => item.IsPremiumAsync(GuildId, CancellationToken.None))
            .ReturnsAsync(true);
        playlistRepository.Setup(item => item.ExistsAsync(GuildId, "Mix", CancellationToken.None))
            .ReturnsAsync(false);
        playlistRepository.Setup(item => item.CreateEmptyAsync(GuildId, "Mix", CancellationToken.None))
            .ReturnsAsync(new PlaylistCreationResult(PlaylistCreationStatus.Created, "Mix", 17));

        using var services = new ServiceCollection()
            .AddSingleton(guildDataRepository.Object)
            .BuildServiceProvider();

        var context = CreateContext();
        context.RequestServices = services;

        var createPlaylistUseCase = new CreatePlaylistUseCase(playlistRepository.Object);

        var result = await PlaylistHandlers.CreateAsync(
            context,
            new CreatePlaylistRequest { Name = " Mix " },
            mobileAppUserRepository.Object,
            createPlaylistUseCase,
            CancellationToken.None);

        var response = Assert.IsType<Created<PlaylistSummaryResponse>>(result);

        Assert.Equal("/api/playlists/17", response.Location);
        Assert.Equal(new PlaylistSummaryResponse("17", "Mix", 0, 0), response.Value);
    }

    private static DefaultHttpContext CreateContext()
    {
        var context = new DefaultHttpContext();
        var identity = new ClaimsIdentity(new[] { new Claim("sub", UserId.ToString()) }, "test");

        context.User = new ClaimsPrincipal(identity);
        context.Items["guildId"] = GuildId;

        return context;
    }
}
