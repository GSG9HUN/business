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
        var repository = new Mock<IGuildAccessRepository>(MockBehavior.Strict);

        repository.Setup(item => item.GetGuildForUserAsync(42, 123, CancellationToken.None))
            .ReturnsAsync((GuildMembership?)null);

        var useCase = new GetGuildUseCase(
            repository.Object,
            new CheckGuildAccessUseCase(repository.Object));

        var result = await useCase.ExecuteAsync(42, 123, CancellationToken.None);

        Assert.Equal(GuildAccessStatus.NotFound, result.Status);
        Assert.Null(result.Membership);
        repository.Verify(item => item.HasGuildAccessAsync(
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
        var repository = new Mock<IGuildAccessRepository>(MockBehavior.Strict);
        var membership = new GuildMembership(123, "fixture", "icon", 8, false, DateTimeOffset.UtcNow);
        var sequence = new MockSequence();

        repository.InSequence(sequence)
            .Setup(item => item.GetGuildForUserAsync(42, 123, CancellationToken.None))
            .ReturnsAsync(membership);
        repository.InSequence(sequence)
            .Setup(item => item.HasGuildAccessAsync(42, 123, CancellationToken.None))
            .ReturnsAsync(hasMembership);

        if (hasMembership)
        {
            repository.InSequence(sequence)
                .Setup(item => item.IsPremiumAsync(123, CancellationToken.None))
                .ReturnsAsync(isPremium);
        }

        var useCase = new GetGuildUseCase(
            repository.Object,
            new CheckGuildAccessUseCase(repository.Object));

        var result = await useCase.ExecuteAsync(42, 123, CancellationToken.None);

        Assert.Equal(expected, result.Status);
        Assert.Equal(expected == GuildAccessStatus.Allowed ? membership : null, result.Membership);
    }
}
