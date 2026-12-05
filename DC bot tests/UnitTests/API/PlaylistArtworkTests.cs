using System.Security.Claims;
using API.Handlers.Playlists;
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
            17, context, mobileAppUserRepository.Object, getPlaylistDetailUseCase, CancellationToken.None);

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
            17, CreateContext(), mobileAppUserRepository.Object, getPlaylistDetailUseCase, CancellationToken.None);

        Assert.IsType<ForbidHttpResult>(result);
        playlistRepository.Verify(item => item.GetTracksAsync(
            It.IsAny<long>(), It.IsAny<CancellationToken>()), Times.Never);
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
