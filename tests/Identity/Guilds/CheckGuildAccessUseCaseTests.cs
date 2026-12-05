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
        var guildAccessRepository = new Mock<IGuildAccessRepository>(MockBehavior.Strict);

        guildAccessRepository.Setup(item => item.HasGuildAccessAsync(42, 123, CancellationToken.None))
            .ReturnsAsync(false);

        var checkGuildAccessUseCase = new CheckGuildAccessUseCase(guildAccessRepository.Object);

        var result = await checkGuildAccessUseCase.ExecuteAsync(42, 123, CancellationToken.None);

        Assert.Equal(GuildAccessStatus.Forbidden, result);
        guildAccessRepository.Verify(item => item.IsPremiumAsync(It.IsAny<ulong>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(true, GuildAccessStatus.Allowed)]
    [InlineData(false, GuildAccessStatus.PremiumRequired)]
    public async Task ExecuteAsync_ExistingMembership_RequiresActivePremium(
        bool isPremium,
        GuildAccessStatus expected)
    {
        var guildAccessRepository = new Mock<IGuildAccessRepository>(MockBehavior.Strict);
        var sequence = new MockSequence();

        guildAccessRepository.InSequence(sequence)
            .Setup(item => item.HasGuildAccessAsync(42, 123, CancellationToken.None))
            .ReturnsAsync(true);
        guildAccessRepository.InSequence(sequence)
            .Setup(item => item.IsPremiumAsync(123, CancellationToken.None))
            .ReturnsAsync(isPremium);

        var checkGuildAccessUseCase = new CheckGuildAccessUseCase(guildAccessRepository.Object);

        var result = await checkGuildAccessUseCase.ExecuteAsync(42, 123, CancellationToken.None);

        Assert.Equal(expected, result);
        guildAccessRepository.Verify(item => item.IsPremiumAsync(123, CancellationToken.None), Times.Once);
    }
}
