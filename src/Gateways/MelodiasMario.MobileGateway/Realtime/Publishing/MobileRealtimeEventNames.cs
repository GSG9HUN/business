namespace MelodiasMario.MobileGateway.Realtime.Publishing;

internal static class MobileRealtimeEventNames
{
    internal const string VolumeChanged = "VolumeChanged";
    internal const string PlaybackSnapshotChanged = "PlaybackSnapshotChanged";
    internal const string QueueSnapshotChanged = "QueueSnapshotChanged";
    internal const string GuildBotStatusChanged = "GuildBotStatusChanged";
    internal const string BotControlCommandUpdated = "BotControlCommandUpdated";
    internal const string AudioEffectsSnapshotChanged = "AudioEffectsSnapshotChanged";
    internal const string ServerSettingsChanged = "ServerSettingsChanged";
    internal const string FavoritesChanged = "FavoritesChanged";
    internal const string GuildListChanged = "GuildListChanged";
    internal const string GuildAccessChanged = "GuildAccessChanged";

    internal const string PlaybackPaused = "PlaybackPaused";
    internal const string PlaybackResumed = "PlaybackResumed";
    internal const string PlaybackPositionChanged = "PlaybackPositionChanged";
    internal const string RepeatModeChanged = "RepeatModeChanged";

    internal const string PlaybackStateDelta = "PlaybackStateDelta";
    internal const string RepeatModeDelta = "RepeatModeDelta";
    internal const string QueueItemsAdded = "QueueItemsAdded";
    internal const string QueueItemRemoved = "QueueItemRemoved";
    internal const string QueueItemMoved = "QueueItemMoved";
    internal const string QueueDelta = "QueueDelta";
    internal const string QueueRevision = "QueueRevision";
    internal const string PlaybackRestarted = "PlaybackRestarted";
}
