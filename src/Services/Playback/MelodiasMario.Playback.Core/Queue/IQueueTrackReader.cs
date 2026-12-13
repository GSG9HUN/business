using MelodiasMario.Playback.Core.Queue.Models;

namespace MelodiasMario.Playback.Core.Queue;

/// <summary>Decodes stored occurrences without exposing the player SDK to Core.</summary>
public interface IQueueTrackReader<TTrack> where TTrack : class
{
    TTrack? Decode(QueueItemRecord item);
    string? ReadLabel(QueueItemRecord item);
    Task<TTrack?> GetCurrentAsync(ulong guildId, CancellationToken cancellationToken);
}
