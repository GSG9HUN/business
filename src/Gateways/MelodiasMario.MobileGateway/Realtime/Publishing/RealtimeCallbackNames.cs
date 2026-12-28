namespace MelodiasMario.MobileGateway.Realtime.Publishing;

/// <summary>SignalR targets chosen by the gateway. Commands and audio operations use their outbox name directly.</summary>
internal static class RealtimeCallbackNames
{
    internal const string PlaybackSnapshotChanged = "PlaybackSnapshotChanged";
    internal const string VolumeChanged = "VolumeChanged";
    internal const string QueueSnapshotChanged = "QueueSnapshotChanged";
    internal const string GuildBotStatusChanged = "GuildBotStatusChanged";
    internal const string ServerSettingsChanged = "ServerSettingsChanged";
    internal const string PlaylistCreated = "PlaylistCreated";
    internal const string PlaylistUpdated = "PlaylistUpdated";
    internal const string PlaylistDeleted = "PlaylistDeleted";
    internal const string PlaylistTracksChanged = "PlaylistTracksChanged";
    internal const string FavoritesChanged = "FavoritesChanged";
    internal const string GuildMembershipChanged = "GuildMembershipChanged";
    internal const string GuildListChanged = "GuildListChanged";
    internal const string GuildAccessChanged = "GuildAccessChanged";
    internal const string PlaybackStateDelta = "PlaybackStateDelta";
    internal const string RepeatModeDelta = "RepeatModeDelta";
    internal const string QueueDelta = "QueueDelta";
    internal const string QueueRevision = "QueueRevision";
    internal const string AudioEffectsSnapshotChanged = "AudioEffectsSnapshotChanged";
}
