namespace MelodiasMario.Playback.Core.Realtime;

/// <summary>Stable outbox event names for playback.</summary>
public static class PlaybackEventNames
{
    public const string PlaybackSnapshotChanged = "PlaybackSnapshotChanged";
    public const string VolumeChanged = "VolumeChanged";
    public const string CurrentTrackChanged = "CurrentTrackChanged";
    public const string PlaybackStarted = "PlaybackStarted";
    public const string PlaybackPaused = "PlaybackPaused";
    public const string PlaybackResumed = "PlaybackResumed";
    public const string PlaybackRestarted = "PlaybackRestarted";
    public const string PlaybackStopped = "PlaybackStopped";
    public const string PlaybackPreviousStarted = "PlaybackPreviousStarted";
    public const string RepeatModeChanged = "RepeatModeChanged";
    public const string PlaybackPositionChanged = "PlaybackPositionChanged";
    public const string PlaybackLoadFailed = "PlaybackLoadFailed";
}
