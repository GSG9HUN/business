namespace MelodiasMario.Playback.Contracts.Realtime;

/// <summary>Outbox operations the gateway can encode as deltas. Other operations retain their original name on a snapshot.</summary>
public static class PlaybackDeltaSources
{
    public const string PlaybackPaused = "PlaybackPaused";
    public const string PlaybackResumed = "PlaybackResumed";
    public const string PlaybackRestarted = "PlaybackRestarted";
    public const string PlaybackPositionChanged = "PlaybackPositionChanged";
    public const string RepeatModeChanged = "RepeatModeChanged";
    public const string QueueItemsAdded = "QueueItemsAdded";
    public const string QueueItemRemoved = "QueueItemRemoved";
    public const string QueueItemMoved = "QueueItemMoved";
}
