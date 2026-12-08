using System.Security.Claims;
using API.Handlers.Playlists;
using API.Requests.Playlists;
using API.Responses.Playlists;
using DC_bot.Interface.Service.Persistence.Models.Playlists;
using DC_bot.Interface.Service.Persistence.Guilds;
using DC_bot.Interface.Service.Persistence.MobileApps;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using LegacyPlaylistRepository = DC_bot.Interface.Service.Persistence.Playlists.IPlaylistRepository;

namespace DC_bot_tests.UnitTests.API;

[Trait("Category", "Unit")]
public sealed class PlaylistArtworkTests
{
    [Fact]
    public async Task GetAsync_AuthorizedEmptyPlaylist_PreservesCustomArtwork()
    {
        var mobileAppUserRepository = new Mock<IMobileAppUserRepository>(MockBehavior.Strict);
        var guildDataRepository = new Mock<IGuildDataRepository>(MockBehavior.Strict);
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);
        var metadata = new PlaylistMetadata(17, 123, "Mix", "https://example.invalid/cover");

        playlistRepository.Setup(item => item.GetByIdAsync(17, CancellationToken.None))
            .ReturnsAsync(metadata);
        mobileAppUserRepository.Setup(item => item.HasGuildAccessAsync(42, 123, CancellationToken.None))
            .ReturnsAsync(true);
        guildDataRepository.Setup(item => item.IsPremiumAsync(123, CancellationToken.None))
            .ReturnsAsync(true);
        playlistRepository.Setup(item => item.GetTracksAsync(17, CancellationToken.None))
            .ReturnsAsync(Array.Empty<PlaylistTrack>());

        using var services = new ServiceCollection()
            .AddSingleton(guildDataRepository.Object)
            .BuildServiceProvider();

        var context = CreateContext();
        context.RequestServices = services;

        var getPlaylistDetailUseCase = new GetPlaylistDetailUseCase(playlistRepository.Object);

        var result = await PlaylistHandlers.GetAsync(
            17, context, mobileAppUserRepository.Object, new GetPlaylistMetadataUseCase(playlistRepository.Object), getPlaylistDetailUseCase, CancellationToken.None);

        var value = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var response = Assert.IsType<PlaylistDetailResponse>(value.Value);

        Assert.Equal("17", response.Id);
        Assert.Equal("123", response.GuildId);
        Assert.Equal(metadata.ArtworkUri, response.ArtworkUri);
        Assert.Equal(0, response.SongCount);
        Assert.Empty(response.Tracks);
    }

    [Fact]
    public async Task GetAsync_DifferentGuildMembership_DoesNotReadTracks()
    {
        var mobileAppUserRepository = new Mock<IMobileAppUserRepository>(MockBehavior.Strict);
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);

        playlistRepository.Setup(item => item.GetByIdAsync(17, CancellationToken.None))
            .ReturnsAsync(new PlaylistMetadata(17, 456, "Private Mix", null));
        mobileAppUserRepository.Setup(item => item.HasGuildAccessAsync(42, 456, CancellationToken.None))
            .ReturnsAsync(false);

        var getPlaylistDetailUseCase = new GetPlaylistDetailUseCase(playlistRepository.Object);

        var result = await PlaylistHandlers.GetAsync(
            17, CreateContext(), mobileAppUserRepository.Object, new GetPlaylistMetadataUseCase(playlistRepository.Object), getPlaylistDetailUseCase, CancellationToken.None);

        Assert.IsType<ForbidHttpResult>(result);
        playlistRepository.Verify(item => item.GetTracksAsync(
            It.IsAny<long>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(false, 404)]
    [InlineData(true, 403)]
    public async Task DeleteAsync_MissingOrUnauthorizedPlaylistNeverWrites(bool exists, int expectedStatus)
    {
        var legacyPlaylistRepository = new Mock<LegacyPlaylistRepository>(MockBehavior.Strict);
        var mobileAppUserRepository = new Mock<IMobileAppUserRepository>(MockBehavior.Strict);
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);
        legacyPlaylistRepository.Setup(item => item.GetByIdAsync(17, CancellationToken.None))
            .ReturnsAsync(exists ? new PlaylistRecord(17, 456, "Private") : null);
        mobileAppUserRepository.Setup(item => item.HasGuildAccessAsync(42, 456, CancellationToken.None))
            .ReturnsAsync(false);

        var result = await PlaylistHandlers.DeleteAsync(
            17, CreateContext(), mobileAppUserRepository.Object, legacyPlaylistRepository.Object,
            new DeletePlaylistUseCase(playlistRepository.Object), CancellationToken.None);

        var status = result is ForbidHttpResult ? 403 : Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode;
        Assert.Equal(expectedStatus, status);
        playlistRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AuthorizedChanges_PreserveConflictInvalidArtworkAndClearResponses()
    {
        var legacyPlaylistRepository = new Mock<LegacyPlaylistRepository>(MockBehavior.Strict);
        var mobileAppUserRepository = new Mock<IMobileAppUserRepository>(MockBehavior.Strict);
        var guildDataRepository = new Mock<IGuildDataRepository>(MockBehavior.Strict);
        var playlistRepository = new Mock<IPlaylistRepository>(MockBehavior.Strict);
        legacyPlaylistRepository.Setup(item => item.GetByIdAsync(17, CancellationToken.None))
            .ReturnsAsync(new PlaylistRecord(17, 123, "Mix"));
        mobileAppUserRepository.Setup(item => item.HasGuildAccessAsync(42, 123, CancellationToken.None)).ReturnsAsync(true);
        guildDataRepository.Setup(item => item.IsPremiumAsync(123, CancellationToken.None)).ReturnsAsync(true);
        playlistRepository.Setup(item => item.ExistsAsync(123, "Taken", CancellationToken.None)).ReturnsAsync(true);
        playlistRepository.Setup(item => item.SetArtworkAsync(
            new PlaylistMutationTarget(123, 17, null), null, CancellationToken.None)).ReturnsAsync(true);
        using var services = new ServiceCollection().AddSingleton(guildDataRepository.Object).BuildServiceProvider();
        var context = CreateContext();
        context.RequestServices = services;
        var renamePlaylistUseCase = new RenamePlaylistUseCase(playlistRepository.Object);
        var setPlaylistArtworkUseCase = new SetPlaylistArtworkUseCase(playlistRepository.Object);

        var duplicate = await PlaylistHandlers.RenameAsync(
            17, new RenamePlaylistRequest(" Taken "), context, mobileAppUserRepository.Object,
            legacyPlaylistRepository.Object, renamePlaylistUseCase, CancellationToken.None);
        var invalid = await PlaylistHandlers.SetArtworkAsync(
            17, new SetPlaylistArtworkRequest("ftp://example.invalid"), context, mobileAppUserRepository.Object,
            legacyPlaylistRepository.Object, setPlaylistArtworkUseCase, CancellationToken.None);
        var cleared = await PlaylistHandlers.SetArtworkAsync(
            17, new SetPlaylistArtworkRequest(null), context, mobileAppUserRepository.Object,
            legacyPlaylistRepository.Object, setPlaylistArtworkUseCase, CancellationToken.None);

        Assert.Equal(409, Assert.IsAssignableFrom<IStatusCodeHttpResult>(duplicate).StatusCode);
        Assert.Equal(400, Assert.IsAssignableFrom<IStatusCodeHttpResult>(invalid).StatusCode);
        Assert.IsType<NoContent>(cleared);
    }

    private static DefaultHttpContext CreateContext()
    {
        var context = new DefaultHttpContext();
        var identity = new ClaimsIdentity(new[] { new Claim("sub", "42") }, "test");

        context.User = new ClaimsPrincipal(identity);
        context.Items["guildId"] = 123UL;

        return context;
    }
}
