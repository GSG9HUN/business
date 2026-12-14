using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Models;

namespace MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Discovery;

/// <summary>Provides provider recommendations and bounded opt-in autoplay without another playback controller.</summary>
public interface IRecommendationService
{

    /// <summary>Shows provider recommendations for the current or searched seed track.</summary>
    Task<PlaybackControlResult> ExecuteAsync(IDiscordMessage message, string arguments, CancellationToken token = default);

    /// <summary>Reads or changes the guild autoplay preference after server-side voice validation.</summary>
    Task<PlaybackControlResult> AutoplayAsync(IDiscordMessage message, string arguments, CancellationToken token = default);

    /// <summary>Invalidates pending automatic decisions and resets the automatic chain after a manual music request.</summary>
    void ManualRequest(ulong guildId);

    /// <summary>Records a completed source identity for recent-repeat protection.</summary>
    void ObserveEnded(ulong guildId, QueueItemRecord item);

    /// <summary>Enqueues at most one recommendation only while the owned queue is still empty.</summary>
    Task<bool> TryEnqueueAsync(PlaybackSession session, QueueItemRecord seed, CancellationToken token = default);
}
