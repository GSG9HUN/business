using MelodiasMario.Playback.Core.Queue.Models;

namespace MelodiasMario.Playback.Core.Playback;

/// <summary>Session-bound effects provided by the active playback host.</summary>
public interface IPlaybackContinuationContext
{
    IPlaybackFeedback Feedback
    {
        get;
    }
    void ObserveEnded(QueueItemRecord item);
    Task<string?> ReloadAsync(QueueItemRecord item);
    Task ReportLoadFailureAsync(QueueItemRecord item);
    Task TryRecommendAsync(QueueItemRecord item, CancellationToken cancellationToken);
    Task ClearCurrentAsync();
    Task NotifyEmptyAsync();
}
