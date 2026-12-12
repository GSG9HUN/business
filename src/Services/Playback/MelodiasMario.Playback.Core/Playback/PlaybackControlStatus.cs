namespace MelodiasMario.Playback.Core.Playback;

/// <summary>Distinguishes a confirmed remote change with pending storage from an uncertain transport.</summary>
public enum PlaybackControlStatus
{
    Information,
    Applied,
    PersistencePending,
    Disconnected,
    WrongVoiceChannel,
    NoTrack,
    InvalidVolume,
    Unsupported,
    Busy,
    Superseded,
    OutcomeUnknown,
    Failed,
    InvalidPosition,
    PositionOutsideTrack,
    TrackNotSeekable,
    FilterChangePending
}
