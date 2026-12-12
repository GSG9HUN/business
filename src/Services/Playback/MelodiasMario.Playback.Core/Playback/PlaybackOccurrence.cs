namespace MelodiasMario.Playback.Core.Playback;

/// <summary>Identifies one ready attempt of one queue item, including repeats of the same source.</summary>
public readonly record struct PlaybackOccurrence(Guid AttemptId, long QueueItemId);
