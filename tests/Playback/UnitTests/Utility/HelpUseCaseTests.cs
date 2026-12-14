using DSharpPlus.Entities;
using MelodiasMario.Playback.Host.Discord.Features.Utility.SlashCommands;
using Moq;
using Xunit;

namespace MelodiasMario.Playback.Tests.UnitTests.Utility;

[Trait("Category", "Unit")]
public sealed class HelpUseCaseTests
{
    [Fact]
    public async Task UnknownDeferredCommandGivesExactlyOneWarning()
    {
        await using var fixture = new UtilityFixture();
        await new HelpSlashCommand(fixture.Executor, null!).ExecuteAsync(fixture.Interaction.Object, "missing");
        fixture.Interaction.Verify(item => item.DeferAsync(), Times.Once);
        Assert.Contains("missing", Assert.Single(fixture.Replies).Description);
    }

    [Fact]
    public async Task AcceptedPanelDoesNotSendFallbackAfterLookupFailure()
    {
        await using var fixture = new UtilityFixture();
        fixture.Message.SetupGet(item => item.HasResponded).Returns(true);
        fixture.Message.Setup(item => item.RespondWithComponentsAsync(It.IsAny<DiscordMessageBuilder>()))
            .ThrowsAsync(new IOException("Response already sent"));
        await fixture.TextAsync("help", "!help ping");
        fixture.Message.Verify(item => item.RespondWithComponentsAsync(It.IsAny<DiscordMessageBuilder>()), Times.Once);
        fixture.Message.Verify(item => item.RespondAsync(It.IsAny<string>()), Times.Never);
        Assert.Empty(fixture.Replies);
    }

    [Fact]
    public async Task InvalidTextArgumentsGiveOneUsageMessage()
    {
        await using var fixture = new UtilityFixture();
        await fixture.TextAsync("help", "!help ping extra");
        Assert.Contains("Usage: !help", Assert.Single(fixture.Replies).Description);
    }
}
