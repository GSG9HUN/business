namespace MelodiasMario.Playback.Core.Queue;

public static class QueueEventNames
{
    public const string PlaybackStopped = "PlaybackStopped";
    public const string QueueCleared = "QueueCleared";
    public const string QueueItemClaimed = "QueueItemClaimed";
    public const string QueueItemMoved = "QueueItemMoved";
    public const string QueueItemRemoved = "QueueItemRemoved";
    public const string QueueItemsAdded = "QueueItemsAdded";
    public const string QueueShuffled = "QueueShuffled";
    public const string QueueSnapshotChanged = "QueueSnapshotChanged";
    public const string RepeatModeChanged = "RepeatModeChanged";
}
