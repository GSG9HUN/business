namespace MelodiasMario.Playback.Core.Queue.Models;

/// <summary>
/// Reports shuffle success and the number of waiting tracks considered.
/// </summary>
/// <param name="Success">The success supplied for this operation.</param>
/// <param name="TrackCount">The track count supplied for this operation.</param>
/// <param name="QueueChanged">A concurrent edit invalidated the observed order.</param>
public sealed record QueueShuffleResult(bool Success, int TrackCount, bool QueueChanged = false);
