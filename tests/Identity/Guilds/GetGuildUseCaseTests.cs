using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using Moq;
using Xunit;

namespace MelodiasMario.Identity.Tests.Guilds;

public sealed class GetGuildUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_UnknownGuild_ReturnsNotFoundBeforeAccessCheck()
    {
        var guildAccessRepository = new Mock<IGuildAccessRepository>(MockBehavior.Strict);

        guildAccessRepository.Setup(item => item.GetGuildForUserAsync(42, 123, CancellationToken.None))
            .ReturnsAsync((GuildMembership?)null);

        var getGuildUseCase = new GetGuildUseCase(
            guildAccessRepository.Object,
            new CheckGuildAccessUseCase(guildAccessRepository.Object));

        var result = await getGuildUseCase.ExecuteAsync(42, 123, CancellationToken.None);

        Assert.Equal(GuildAccessStatus.NotFound, result.Status);
        Assert.Null(result.Membership);
        guildAccessRepository.Verify(item => item.HasGuildAccessAsync(
            It.IsAny<ulong>(),
            It.IsAny<ulong>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(false, false, GuildAccessStatus.Forbidden)]
    [InlineData(true, false, GuildAccessStatus.PremiumRequired)]
    [InlineData(true, true, GuildAccessStatus.Allowed)]
    public async Task ExecuteAsync_VisibleGuild_ReturnsMembershipOnlyWhenAuthorized(
        bool hasMembership,
        bool isPremium,
        GuildAccessStatus expected)
    {
        var guildAccessRepository = new Mock<IGuildAccessRepository>(MockBehavior.Strict);
        var membership = new GuildMembership(123, "fixture", "icon", 8, false, DateTimeOffset.UtcNow);
        var sequence = new MockSequence();

        guildAccessRepository.InSequence(sequence)
            .Setup(item => item.GetGuildForUserAsync(42, 123, CancellationToken.None))
            .ReturnsAsync(membership);
        guildAccessRepository.InSequence(sequence)
            .Setup(item => item.HasGuildAccessAsync(42, 123, CancellationToken.None))
            .ReturnsAsync(hasMembership);

        if (hasMembership)
        {
            guildAccessRepository.InSequence(sequence)
                .Setup(item => item.IsPremiumAsync(123, CancellationToken.None))
                .ReturnsAsync(isPremium);
        }

        var getGuildUseCase = new GetGuildUseCase(
            guildAccessRepository.Object,
            new CheckGuildAccessUseCase(guildAccessRepository.Object));

        var result = await getGuildUseCase.ExecuteAsync(42, 123, CancellationToken.None);

        Assert.Equal(expected, result.Status);
        Assert.Equal(expected == GuildAccessStatus.Allowed ? membership : null, result.Membership);
    }
}
