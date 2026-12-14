using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Features.Utility.SlashCommands;
using Moq;
using Xunit;

namespace MelodiasMario.Playback.Tests.UnitTests.Utility;

[Trait("Category", "Unit")]
public sealed class PingUseCaseTests
{
    [Fact]
    public async Task TextAndSlashSendTheSameSingleNonDeferredReply()
    {
        await using var fixture = new UtilityFixture();
        await fixture.TextAsync("PING", "!PING");
        var expected = Assert.Single(fixture.Replies);
        fixture.Replies.Clear();
        await new PingSlashCommand(fixture.Executor, null!).ExecuteAsync(fixture.Interaction.Object);
        Assert.Equal(expected.Description, Assert.Single(fixture.Replies).Description);
        fixture.Interaction.Verify(item => item.DeferAsync(), Times.Never);
    }

    [Fact]
    public async Task BotIsIgnoredBeforeUsageAndInvalidHumanInputGetsOneHint()
    {
        await using var fixture = new UtilityFixture();
        fixture.Users.SetupSequence(item => item.IsBotUser(fixture.Message.Object)).Returns(true).Returns(false);
        await fixture.TextAsync("ping", "!ping extra");
        Assert.Empty(fixture.Replies);
        await fixture.TextAsync("ping", "!ping extra");
        Assert.Contains("Usage: !ping", Assert.Single(fixture.Replies).Description);
    }

    [Fact]
    public async Task CancelledInteractionIsNotAcknowledged()
    {
        await using var fixture = new UtilityFixture();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fixture.Executor.ExecuteAsync(
            new SlashCommandExecutionRequest("ping", fixture.Interaction.Object), new CancellationToken(true)));
        fixture.Interaction.VerifyNoOtherCalls();
    }
}
