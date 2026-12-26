namespace MelodiasMario.Playback.Core.Realtime;

/// <summary>Stable outbox event names for queue.</summary>
public static class QueueEventNames
{
    public const string QueueSnapshotChanged = "QueueSnapshotChanged";
    public const string QueueItemsAdded = "QueueItemsAdded";
    public const string QueueItemRemoved = "QueueItemRemoved";
    public const string QueueCleared = "QueueCleared";
    public const string QueueShuffled = "QueueShuffled";
    public const string QueueItemMoved = "QueueItemMoved";
    public const string QueueItemClaimed = "QueueItemClaimed";
}
