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
        var guildAccessRepository = new Mock<IGuildAccessRepository>(MockBehavior.Strict);
        var guildBotStatusRepository = new Mock<IGuildBotStatusRepository>(MockBehavior.Strict);
        IReadOnlyList<GuildMembership> guilds = new[]
        {
            new GuildMembership(123, "first", "a_icon", 8, false, DateTimeOffset.UtcNow),
            new GuildMembership(456, "second", null, 0, false, DateTimeOffset.UtcNow)
        };

        guildAccessRepository.Setup(item => item.GetGuildsForUserAsync(42, CancellationToken.None))
            .ReturnsAsync(guilds);
        guildBotStatusRepository.Setup(item => item.GetByGuildIdsAsync(
            It.Is<IReadOnlyCollection<ulong>>(ids => ids.SequenceEqual(new ulong[] { 123, 456 })),
            CancellationToken.None))
            .ReturnsAsync(new Dictionary<ulong, GuildBotStatusRecord>());

        var getGuildsUseCase = new GetGuildsUseCase(guildAccessRepository.Object);

        var result = await GuildHandler.Guilds(CreateContext(), getGuildsUseCase, guildBotStatusRepository.Object, CancellationToken.None);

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
        var guildAccessRepository = new Mock<IGuildAccessRepository>(MockBehavior.Strict);
        var guildBotStatusRepository = new Mock<IGuildBotStatusRepository>(MockBehavior.Strict);
        var guild = new GuildMembership(123, "fixture", null, 0, false, DateTimeOffset.UtcNow);

        guildAccessRepository.Setup(item => item.GetGuildForUserAsync(42, 123, CancellationToken.None))
            .ReturnsAsync(guild);
        guildAccessRepository.Setup(item => item.HasGuildAccessAsync(42, 123, CancellationToken.None))
            .ReturnsAsync(true);
        guildAccessRepository.Setup(item => item.IsPremiumAsync(123, CancellationToken.None))
            .ReturnsAsync(false);

        var getGuildUseCase = new GetGuildUseCase(guildAccessRepository.Object, new CheckGuildAccessUseCase(guildAccessRepository.Object));
        var context = CreateContext();

        var result = await GuildHandler.Guild(context, getGuildUseCase, guildBotStatusRepository.Object, CancellationToken.None);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);

        Assert.Equal(403, status.StatusCode);
        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
        guildBotStatusRepository.VerifyNoOtherCalls();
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
