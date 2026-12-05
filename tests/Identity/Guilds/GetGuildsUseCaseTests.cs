using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using Moq;
using Xunit;

namespace MelodiasMario.Identity.Tests.Guilds;

public sealed class GetGuildsUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_ReturnsVisibleGuildsInRepositoryOrderWithoutPremiumFiltering()
    {
        var guildAccessRepository = new Mock<IGuildAccessRepository>(MockBehavior.Strict);
        IReadOnlyList<GuildMembership> memberships = new[]
        {
            new GuildMembership(123, "first", null, 0, false, DateTimeOffset.UtcNow),
            new GuildMembership(456, "second", null, 8, false, DateTimeOffset.UtcNow)
        };

        guildAccessRepository.Setup(item => item.GetGuildsForUserAsync(42, CancellationToken.None))
            .ReturnsAsync(memberships);

        var getGuildsUseCase = new GetGuildsUseCase(guildAccessRepository.Object);

        var result = await getGuildsUseCase.ExecuteAsync(42, CancellationToken.None);

        Assert.Equal(memberships, result);
        guildAccessRepository.Verify(item => item.GetGuildsForUserAsync(42, CancellationToken.None), Times.Once);
        guildAccessRepository.VerifyNoOtherCalls();
    }
}
