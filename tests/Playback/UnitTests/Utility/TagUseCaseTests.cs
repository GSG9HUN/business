using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Features.Utility.SlashCommands;
using Moq;
using Xunit;

namespace MelodiasMario.Playback.Tests.UnitTests.Utility;

[Trait("Category", "Unit")]
public sealed class TagUseCaseTests
{
    [Theory]
    [InlineData("12")]
    [InlineData("<@12>")]
    [InlineData("<@!12>")]
    [InlineData("ALICE")]
    public async Task TextAndDeferredSlashResolveTheSameGuildMember(string reference)
    {
        await using var fixture = new UtilityFixture();
        var member = Mock.Of<IDiscordMember>(item => item.Id == 12 && item.Mention == "<@12>" && item.Username == "Alice");
        fixture.Guild.Setup(item => item.GetAllMembersAsync()).ReturnsAsync([member]);
        await fixture.TextAsync("tag", "!tag " + reference);
        var expected = Assert.Single(fixture.Replies);
        Assert.Contains("<@12>", expected.Description);
        fixture.Replies.Clear();
        await new TagSlashCommand(fixture.Executor, null!).ExecuteAsync(fixture.Interaction.Object, member.Mention);
        Assert.Equal(expected.Description, Assert.Single(fixture.Replies).Description);
        fixture.Interaction.Verify(item => item.DeferAsync(), Times.Once);
    }

    [Fact]
    public async Task GuildOnlyAndMissingArgumentDoNotLoadMembers()
    {
        await using var fixture = new UtilityFixture();
        fixture.Interaction.SetupGet(item => item.Guild).Returns((IDiscordGuild?)null);
        await new TagSlashCommand(fixture.Executor, null!).ExecuteAsync(fixture.Interaction.Object, "<@12>");
        Assert.Single(fixture.Replies);
        fixture.Interaction.Verify(item => item.DeferAsync(), Times.Never);
        fixture.Replies.Clear();
        await fixture.TextAsync("tag", "!tag");
        Assert.Contains("Usage: !tag", Assert.Single(fixture.Replies).Description);
        fixture.Guild.Verify(item => item.GetAllMembersAsync(), Times.Never);
    }
}
