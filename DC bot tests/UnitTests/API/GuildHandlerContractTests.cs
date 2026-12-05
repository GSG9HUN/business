using System.Security.Claims;
using API.Handlers.Guilds;
using API.Responses.Guilds;
using DC_bot.Interface.Service.Persistence.GuildBotStatus;
using DC_bot.Interface.Service.Persistence.Models.GuildBotStatus;
using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;

namespace DC_bot_tests.UnitTests.API;

[Trait("Category", "Unit")]
public sealed class GuildHandlerContractTests
{
    [Fact]
    public async Task Guilds_ReturnsAllMembershipsWithDefaultBotStatus()
    {
        var repository = new Mock<IGuildAccessRepository>(MockBehavior.Strict);
        var botStatus = new Mock<IGuildBotStatusRepository>(MockBehavior.Strict);
        IReadOnlyList<GuildMembership> guilds = new[]
        {
            new GuildMembership(123, "first", "a_icon", 8, false, DateTimeOffset.UtcNow),
            new GuildMembership(456, "second", null, 0, false, DateTimeOffset.UtcNow)
        };

        repository.Setup(item => item.GetGuildsForUserAsync(42, CancellationToken.None))
            .ReturnsAsync(guilds);
        botStatus.Setup(item => item.GetByGuildIdsAsync(
            It.Is<IReadOnlyCollection<ulong>>(ids => ids.SequenceEqual(new ulong[] { 123, 456 })),
            CancellationToken.None))
            .ReturnsAsync(new Dictionary<ulong, GuildBotStatusRecord>());

        var useCase = new GetGuildsUseCase(repository.Object);

        var result = await GuildHandler.Guilds(CreateContext(), useCase, botStatus.Object, CancellationToken.None);

        var value = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var response = Assert.IsType<List<GuildSummaryResponse>>(value.Value);

        Assert.Equal(new ulong[] { 123, 456 }, response.Select(guild => guild.GuildId));
        Assert.Equal("Admin", response[0].AccessLevel);
        Assert.Equal("Member", response[1].AccessLevel);
        Assert.Equal("https://cdn.discordapp.com/icons/123/a_icon.gif?size=128", response[0].IconUrl);
        Assert.Null(response[1].IconUrl);
        Assert.Equal(new GuildBotStatusResponse(false, null, 0), response[0].BotStatus);
    }

    [Fact]
    public async Task Guild_InactivePremium_DoesNotReadBotStatus()
    {
        var repository = new Mock<IGuildAccessRepository>(MockBehavior.Strict);
        var botStatus = new Mock<IGuildBotStatusRepository>(MockBehavior.Strict);
        var guild = new GuildMembership(123, "fixture", null, 0, false, DateTimeOffset.UtcNow);

        repository.Setup(item => item.GetGuildForUserAsync(42, 123, CancellationToken.None))
            .ReturnsAsync(guild);
        repository.Setup(item => item.HasGuildAccessAsync(42, 123, CancellationToken.None))
            .ReturnsAsync(true);
        repository.Setup(item => item.IsPremiumAsync(123, CancellationToken.None))
            .ReturnsAsync(false);

        var useCase = new GetGuildUseCase(repository.Object, new CheckGuildAccessUseCase(repository.Object));
        var context = CreateContext();

        var result = await GuildHandler.Guild(context, useCase, botStatus.Object, CancellationToken.None);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);

        Assert.Equal(403, status.StatusCode);
        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
        botStatus.VerifyNoOtherCalls();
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
