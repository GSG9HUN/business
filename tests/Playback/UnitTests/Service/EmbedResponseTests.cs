using DSharpPlus.Entities;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;

namespace MelodiasMario.Playback.Tests.UnitTests.Service;

[Trait("Category", "Unit")]
public sealed class EmbedResponseTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task InteractionUsesOneInitialResponseThenOneRequestedFollowup(bool defer)
    {
        var adapter = new RecordingAdapter();
        var context = new SlashInteractionContextWrapper(adapter);
        var embed = new DiscordEmbedBuilder().WithDescription("first").Build();
        if (defer)
        {
            await context.DeferAsync();
            await context.DeferAsync();
        }

        await context.RespondAsync(embed);
        await context.RespondAsync("next");
        Assert.True(context.HasResponded);
        Assert.Equal(defer ? new[] { "defer", "edit", "followup" } : new[] { "respond", "followup" }, adapter.Operations);
    }

    [Fact]
    public async Task RejectedEmbedFallsBackToOneBoundedTextEdit()
    {
        var adapter = new RecordingAdapter();
        var context = new SlashInteractionContextWrapper(adapter);
        await context.DeferAsync();
        adapter.RejectEmbed = true;
        await context.RespondAsync(new DiscordEmbedBuilder().WithDescription(new string('x', 3000)).Build());
        Assert.Equal(new[] { "defer", "edit", "text" }, adapter.Operations);
        Assert.InRange(adapter.Fallback!.Length, 1, 2000);
    }

    [Theory]
    [InlineData("speed", LocalizationKeys.ResponseSpeedSuccessTitle)]
    [InlineData("seek", LocalizationKeys.ResponseSeekSuccessTitle)]
    [InlineData("move", LocalizationKeys.ResponseMoveSuccessTitle)]
    [InlineData("favorite", LocalizationKeys.ResponseFavoriteSuccessTitle)]
    public void FeaturePresentersKeepResultSpecificTitles(string name, string expected)
    {
        Assert.Equal(expected, ResponseTitles.ForCommand(name.ToUpperInvariant(), LocalizationKeys.ResponseSuccessTitle));
        Assert.Equal(LocalizationKeys.ResponseOutcomeRepeatCommandRepeatingOnTitle,
            ResponseTitles.ForOutcome(LocalizationKeys.RepeatCommandRepeatingOn, "missing"));
    }

    private sealed class RecordingAdapter : ISlashCommandContextAdapter
    {
        public List<string> Operations { get; } = [];
        public string? Fallback
        {
            get; private set;
        }
        public bool RejectEmbed
        {
            get; set;
        }
        public DiscordGuild? Guild => null;
        public DiscordChannel Channel => throw new NotSupportedException();
        public DiscordUser User => throw new NotSupportedException();
        public DiscordMember? Member => null;

        public Task DeferResponseAsync() => Record("defer");
        public Task RespondAsync(string message) => Record("respond-text");
        public Task RespondAsync(DiscordEmbed embed) => Record("respond");
        public Task FollowupAsync(string message) => Record("followup");
        public Task FollowupAsync(DiscordEmbed embed) => Record("followup-embed");

        public Task EditResponseAsync(string message)
        {
            Fallback = message;
            return Record("text");
        }

        public Task EditResponseAsync(DiscordEmbed embed)
        {
            Operations.Add("edit");
            return RejectEmbed ? Task.FromException(new IOException()) : Task.CompletedTask;
        }

        private Task Record(string action)
        {
            Operations.Add(action);
            return Task.CompletedTask;
        }
    }
}
