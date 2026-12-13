using System.Security.Claims;
using API.Handlers.BotControl;
using API.Handlers.Playback;
using API.Responses.BotControl;
using API.Services.Playback;
using DC_bot.Interface.Service.Persistence.MobileApps;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using MelodiasMario.Playback.Contracts.BotCommands.V1;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace DC_bot_tests.UnitTests.API;

[Trait("Category", "Unit")]
public sealed class MobileCommandClientTests
{
    [Fact]
    public async Task PublicAcceptedLocationAndOwnerPollingPreserveCommandIdentityAndGuildAccess()
    {
        var access = new Mock<ICheckGuildAccessUseCase>();
        access.SetupSequence(x => x.ExecuteAsync(42, 123, default))
            .ReturnsAsync(GuildAccessStatus.Allowed).ReturnsAsync(GuildAccessStatus.Allowed)
            .ReturnsAsync(GuildAccessStatus.Forbidden);
        await using var services = new ServiceCollection().AddSingleton(access.Object).BuildServiceProvider();
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "42")], "test")),
            RequestServices = services
        };
        context.Items["guildId"] = 123UL;
        context.Items["commandName"] = "pause";
        context.Request.Headers["Idempotency-Key"] = "retry";
        var bridge = new Mock<IPlaybackCommandBridge>(MockBehavior.Strict);
        var command = new BotCommandContract("id", 123, 42, "pause", "Pending", null, DateTimeOffset.UtcNow, null, null, null);
        bridge.Setup(x => x.SubmitAsync(new SubmitBotCommand(123, 42, "pause", null, "retry"), default))
            .ReturnsAsync(command);
        bridge.Setup(x => x.StatusAsync("id", 42, default)).ReturnsAsync(command with { State = "Done", ResultJson = "{}" });
        var client = new MobileCommandClient(bridge.Object, new HttpContextAccessor { HttpContext = context });
        var users = Mock.Of<IMobileAppUserRepository>();
        var result = await PlaybackHandlers.ExecuteAsync(context, client, users, default);
        var accepted = Assert.IsType<Accepted<BotControlCommandResponse>>(result);
        Assert.Equal(202, accepted.StatusCode);
        Assert.Equal("/api/commands/id", accepted.Location);
        Assert.Equal(new BotControlCommandResponse("id", "pause", "pending"), accepted.Value);
        var status = await BotControlCommandHandler.GetStatusAsync("id", context, client, users, default);
        var reply = Assert.IsType<Ok<BotControlCommandStatusResponse>>(status).Value!;
        Assert.Equal("id", reply.CommandId);
        Assert.Equal("123", reply.GuildId);
        Assert.Equal("done", reply.State);
        Assert.Equal("{}", reply.ResultJson);
        Assert.IsType<ForbidHttpResult>(await BotControlCommandHandler.GetStatusAsync("id", context, client, users, default));
    }
}
