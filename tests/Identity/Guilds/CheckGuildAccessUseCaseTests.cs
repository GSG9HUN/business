using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using Moq;
using Xunit;

namespace MelodiasMario.Identity.Tests.Guilds;

public sealed class CheckGuildAccessUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_MissingMembership_DoesNotCheckPremium()
    {
        var repository = new Mock<IGuildAccessRepository>(MockBehavior.Strict);

        repository.Setup(item => item.HasGuildAccessAsync(42, 123, CancellationToken.None))
            .ReturnsAsync(false);

        var useCase = new CheckGuildAccessUseCase(repository.Object);

        var result = await useCase.ExecuteAsync(42, 123, CancellationToken.None);

        Assert.Equal(GuildAccessStatus.Forbidden, result);
        repository.Verify(item => item.IsPremiumAsync(It.IsAny<ulong>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(true, GuildAccessStatus.Allowed)]
    [InlineData(false, GuildAccessStatus.PremiumRequired)]
    public async Task ExecuteAsync_ExistingMembership_RequiresActivePremium(
        bool isPremium,
        GuildAccessStatus expected)
    {
        var repository = new Mock<IGuildAccessRepository>(MockBehavior.Strict);
        var sequence = new MockSequence();

        repository.InSequence(sequence)
            .Setup(item => item.HasGuildAccessAsync(42, 123, CancellationToken.None))
            .ReturnsAsync(true);
        repository.InSequence(sequence)
            .Setup(item => item.IsPremiumAsync(123, CancellationToken.None))
            .ReturnsAsync(isPremium);

        var useCase = new CheckGuildAccessUseCase(repository.Object);

        var result = await useCase.ExecuteAsync(42, 123, CancellationToken.None);

        Assert.Equal(expected, result);
        repository.Verify(item => item.IsPremiumAsync(123, CancellationToken.None), Times.Once);
    }
}
