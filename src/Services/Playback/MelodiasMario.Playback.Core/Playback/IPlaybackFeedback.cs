using MelodiasMario.Playback.Core.Queue.Models;

namespace MelodiasMario.Playback.Core.Playback;

/// <summary>Request-scoped presentation. Notification failures cannot change an accepted operation.</summary>
public interface IPlaybackFeedback
{
    void Report(Exception exception, Guid operationId, string phase);
    Task QueuedAsync(QueueItemToEnqueue first, int count, bool priority, CancellationToken cancellationToken);
    Task NowPlayingAsync(string serializedTrack, long itemId, TimeSpan? position, CancellationToken cancellationToken);
}
