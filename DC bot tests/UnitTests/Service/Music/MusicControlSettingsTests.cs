using MelodiasMario.Playback.Core.Playback.Internal;

namespace DC_bot_tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class MusicControlSettingsTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    [InlineData(4, 2)]
    [InlineData(5, 3)]
    public void ThresholdRoundsUpWithAtLeastOneVote(int humans, int expected) =>
        Assert.Equal(expected, SkipVoting.RequiredVotes(humans));

    [Fact]
    public void OnlyRequesterOrConfiguredDjCanBypassAnEnabledVote()
    {
        Assert.True(SkipVoting.CanSkipWithoutVoting(true, "<@1>", 1, null, []));
        Assert.True(SkipVoting.CanSkipWithoutVoting(true, "<@!1>", 1, null, []));
        Assert.True(SkipVoting.CanSkipWithoutVoting(true, null, 1, 5, [3, 5]));
        Assert.True(SkipVoting.CanSkipWithoutVoting(false, null, 1, null, []));
        Assert.False(SkipVoting.CanSkipWithoutVoting(true, "<@11>", 1, 5, [3]));
    }

    [Fact]
    public void DeparturesUpdateThresholdAndRemoveVotesBeforeRejoin()
    {
        var voting = new SkipVoting();
        var attempt = Guid.NewGuid();
        ulong[] listeners = [1, 2, 3, 3];
        Assert.Equal((0, 2), voting.RegisterVote(1, 2, attempt, listeners, 9));
        Assert.Equal((1, 2), voting.RegisterVote(1, 2, attempt, listeners, 1));
        Assert.Equal((1, 2), voting.RegisterVote(1, 2, attempt, listeners, 1));
        Assert.Null(voting.Snapshot(1, 2, attempt, listeners).Voter);
        Assert.Equal(1UL, voting.Snapshot(1, 2, attempt, [1, 2]).Voter);
        voting.Depart(1, 2, 1);
        Assert.Equal(0, voting.Snapshot(1, 2, attempt, listeners).Count);
    }

    [Fact]
    public void VotesCannotCrossGuildGenerationOrAttempt()
    {
        var voting = new SkipVoting();
        var attempt = Guid.NewGuid();
        voting.RegisterVote(1, 2, attempt, [1], 1);
        Assert.Null(voting.Snapshot(2, 2, attempt, [1]).Voter);
        Assert.Null(voting.Snapshot(1, 3, attempt, [1]).Voter);
        Assert.Null(voting.Snapshot(1, 2, Guid.NewGuid(), [1]).Voter);
        voting.Forget(1);
        Assert.Null(voting.Snapshot(1, 2, attempt, [1]).Voter);
    }
}
