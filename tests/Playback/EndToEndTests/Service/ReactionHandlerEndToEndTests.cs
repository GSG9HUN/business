using DSharpPlus.Entities;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Discord.Common.Reactions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace MelodiasMario.Playback.Tests.EndToEndTests.Service;

/// <summary>Exercise the registered handler through the playback boundary without a Discord connection.</summary>
[Trait("Category", "Integration")]
public sealed class ReactionHandlerEndToEndTests
{
    [Fact]
    public async Task AddedAndRemovedReactionsUseOnePlaybackActionAndOneSubscription()
    {
        var playback = new Mock<IReactionPlayback>();
        var message = Mock.Of<IDiscordMessage>();
        var member = Mock.Of<IDiscordMember>();
        var responses = Mock.Of<IResponseBuilder>();
        var language = Mock.Of<ILocalizationService>();
        var handler = new ReactionHandlerService(playback.Object, NullLogger<ReactionHandlerService>.Instance,
            new ReactionControlMessageService(language, responses), new ReactionContextFactory(),
            new ReactionActionDispatcher(playback.Object, language, responses));
        handler.RegisterHandler(null!);
        handler.RegisterHandler(null!);
        await handler.ExecuteOnReactionAddedAsync(ReactionControlEmojis.PauseEmoji, message, member);
        await handler.ExecuteOnReactionRemovedAsync(ReactionControlEmojis.PauseEmojiName, message, member);
        await handler.ExecuteOnReactionAddedAsync(ReactionControlEmojis.SkipEmoji, message, member);
        await handler.ExecuteOnReactionAddedAsync("unknown", message, member);
        handler.UnregisterHandler(null!);
        handler.UnregisterHandler(null!);
        playback.Verify(x => x.PauseAsync(message, member, default), Times.Once);
        playback.Verify(x => x.ResumeAsync(message, member, default), Times.Once);
        playback.Verify(x => x.SkipAsync(message, member, default), Times.Once);
        playback.VerifyAdd(x => x.TrackStarted += It.IsAny<Func<IDiscordChannel, DiscordEmbed, Task>>(), Times.Once);
        playback.VerifyRemove(x => x.TrackStarted -= It.IsAny<Func<IDiscordChannel, DiscordEmbed, Task>>(), Times.Once);
        playback.VerifyNoOtherCalls();
    }
}
