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
        var users = new Mock<IMobileAppUserRepository>(MockBehavior.Strict);
        var commands = new Mock<IBotControlCommandsRepository>(MockBehavior.Strict);

        var result = await PlaybackHandlers.ExecuteAsync(
            context,
            commands.Object,
            users.Object,
            CancellationToken.None);

        Assert.IsType<UnauthorizedHttpResult>(result);

        users.VerifyNoOtherCalls();
        commands.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_NotAMember_RejectsBeforePremiumLookup()
    {
        var context = CreateContext(authenticated: true);
        var users = new Mock<IMobileAppUserRepository>(MockBehavior.Strict);
        var guilds = new Mock<IGuildDataRepository>(MockBehavior.Strict);
        var commands = new Mock<IBotControlCommandsRepository>(MockBehavior.Strict);

        users.Setup(repository => repository.HasGuildAccessAsync(UserId, GuildId, CancellationToken.None))
            .ReturnsAsync(false);

        using var services = new ServiceCollection()
            .AddSingleton(guilds.Object)
            .BuildServiceProvider();

        context.RequestServices = services;

        var result = await PlaybackHandlers.ExecuteAsync(
            context,
            commands.Object,
            users.Object,
            CancellationToken.None);

        Assert.IsType<ForbidHttpResult>(result);

        users.Verify(repository => repository.HasGuildAccessAsync(UserId, GuildId, CancellationToken.None), Times.Once);
        guilds.VerifyNoOtherCalls();
        commands.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_InactivePremium_RejectsWithoutEnqueue()
    {
        var context = CreateContext(authenticated: true);
        var users = new Mock<IMobileAppUserRepository>(MockBehavior.Strict);
        var guilds = new Mock<IGuildDataRepository>(MockBehavior.Strict);
        var commands = new Mock<IBotControlCommandsRepository>(MockBehavior.Strict);

        var sequence = new MockSequence();

        users.InSequence(sequence)
            .Setup(repository => repository.HasGuildAccessAsync(UserId, GuildId, CancellationToken.None))
            .ReturnsAsync(true);

        guilds.InSequence(sequence)
            .Setup(repository => repository.IsPremiumAsync(GuildId, CancellationToken.None))
            .ReturnsAsync(false);

        using var services = new ServiceCollection()
            .AddSingleton(guilds.Object)
            .BuildServiceProvider();

        context.RequestServices = services;

        var result = await PlaybackHandlers.ExecuteAsync(
            context,
            commands.Object,
            users.Object,
            CancellationToken.None);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);

        Assert.Equal(StatusCodes.Status403Forbidden, status.StatusCode);
        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());

        var value = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var json = JsonSerializer.SerializeToElement(value.Value);

        Assert.Equal("PremiumRequired", json.GetProperty("ErrorCode").GetString());
        Assert.Equal("not premium member", json.GetProperty("ErrorMessage").GetString());

        users.Verify(repository => repository.HasGuildAccessAsync(UserId, GuildId, CancellationToken.None), Times.Once);
        guilds.Verify(repository => repository.IsPremiumAsync(GuildId, CancellationToken.None), Times.Once);
        commands.VerifyNoOtherCalls();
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
