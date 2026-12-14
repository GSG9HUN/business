namespace MelodiasMario.Playback.Core.Queue.Models;

/// <summary>
/// Carries immutable queue item removal values within Playback.
/// </summary>
/// <param name = "Success">The success value used by this storage contract.</param>
/// <param name = "QueueSize">The queue size value used by this storage contract.</param>
/// <param name = "RemovedItem">The removed item value used by this storage contract.</param>
public sealed record QueueItemRemovalRecord(bool Success, int QueueSize, QueueItemRecord? RemovedItem);
