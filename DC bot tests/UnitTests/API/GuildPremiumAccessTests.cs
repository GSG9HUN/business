using System.Security.Claims;
using System.Text.Json;
using API.Handlers.Playback;
using DC_bot.Interface.Service.Persistence.BotControl;
using DC_bot.Interface.Service.Persistence.Guilds;
using DC_bot.Interface.Service.Persistence.MobileApps;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace DC_bot_tests.UnitTests.API;

/// <summary>
/// Verifies that a mobile playback request cannot bypass membership or premium authorization.
/// </summary>
[Trait("Category", "Unit")]
public sealed class GuildPremiumAccessTests
{
    private const ulong UserId = 42;
    private const ulong GuildId = 123;

    [Fact]
    public async Task ExecuteAsync_MissingSubject_RejectsBeforeMembershipLookup()
    {
        var context = CreateContext(authenticated: false);
        var mobileAppUserRepository = new Mock<IMobileAppUserRepository>(MockBehavior.Strict);
        var botControlCommandsRepository = new Mock<IBotControlCommandsRepository>(MockBehavior.Strict);

        var result = await PlaybackHandlers.ExecuteAsync(
            context,
            botControlCommandsRepository.Object,
            mobileAppUserRepository.Object,
            CancellationToken.None);

        Assert.IsType<UnauthorizedHttpResult>(result);

        mobileAppUserRepository.VerifyNoOtherCalls();
        botControlCommandsRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_NotAMember_RejectsBeforePremiumLookup()
    {
        var context = CreateContext(authenticated: true);
        var mobileAppUserRepository = new Mock<IMobileAppUserRepository>(MockBehavior.Strict);
        var guildDataRepository = new Mock<IGuildDataRepository>(MockBehavior.Strict);
        var botControlCommandsRepository = new Mock<IBotControlCommandsRepository>(MockBehavior.Strict);

        mobileAppUserRepository.Setup(repository => repository.HasGuildAccessAsync(UserId, GuildId, CancellationToken.None))
            .ReturnsAsync(false);

        using var services = new ServiceCollection()
            .AddSingleton(guildDataRepository.Object)
            .BuildServiceProvider();

        context.RequestServices = services;

        var result = await PlaybackHandlers.ExecuteAsync(
            context,
            botControlCommandsRepository.Object,
            mobileAppUserRepository.Object,
            CancellationToken.None);

        Assert.IsType<ForbidHttpResult>(result);

        mobileAppUserRepository.Verify(repository => repository.HasGuildAccessAsync(UserId, GuildId, CancellationToken.None), Times.Once);
        guildDataRepository.VerifyNoOtherCalls();
        botControlCommandsRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_InactivePremium_RejectsWithoutEnqueue()
    {
        var context = CreateContext(authenticated: true);
        var mobileAppUserRepository = new Mock<IMobileAppUserRepository>(MockBehavior.Strict);
        var guildDataRepository = new Mock<IGuildDataRepository>(MockBehavior.Strict);
        var botControlCommandsRepository = new Mock<IBotControlCommandsRepository>(MockBehavior.Strict);

        var sequence = new MockSequence();

        mobileAppUserRepository.InSequence(sequence)
            .Setup(repository => repository.HasGuildAccessAsync(UserId, GuildId, CancellationToken.None))
            .ReturnsAsync(true);

        guildDataRepository.InSequence(sequence)
            .Setup(repository => repository.IsPremiumAsync(GuildId, CancellationToken.None))
            .ReturnsAsync(false);

        using var services = new ServiceCollection()
            .AddSingleton(guildDataRepository.Object)
            .BuildServiceProvider();

        context.RequestServices = services;

        var result = await PlaybackHandlers.ExecuteAsync(
            context,
            botControlCommandsRepository.Object,
            mobileAppUserRepository.Object,
            CancellationToken.None);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);

        Assert.Equal(StatusCodes.Status403Forbidden, status.StatusCode);
        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());

        var value = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var json = JsonSerializer.SerializeToElement(value.Value);

        Assert.Equal("PremiumRequired", json.GetProperty("ErrorCode").GetString());
        Assert.Equal("not premium member", json.GetProperty("ErrorMessage").GetString());

        mobileAppUserRepository.Verify(repository => repository.HasGuildAccessAsync(UserId, GuildId, CancellationToken.None), Times.Once);
        guildDataRepository.Verify(repository => repository.IsPremiumAsync(GuildId, CancellationToken.None), Times.Once);
        botControlCommandsRepository.VerifyNoOtherCalls();
    }

    private static DefaultHttpContext CreateContext(bool authenticated)
    {
        var context = new DefaultHttpContext();

        context.Items["guildId"] = GuildId;
        context.Items["commandName"] = "skip";

        if (authenticated)
        {
            var identity = new ClaimsIdentity(new[] { new Claim("sub", "42") }, "test");
            context.User = new ClaimsPrincipal(identity);
        }

        return context;
    }
}
