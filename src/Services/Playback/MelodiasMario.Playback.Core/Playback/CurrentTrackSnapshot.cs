namespace MelodiasMario.Playback.Core.Playback;

/// <summary>Immutable SDK-free view of one player track. Identity is local to this process.</summary>
public sealed record CurrentTrackSnapshot(
    Guid Identity,
    string Author,
    string Title,
    TimeSpan Position,
    TimeSpan Duration,
    bool IsLiveStream,
    float VolumePercent)
{
    public bool IsSeekable
    {
        get; init;
    }
    public bool IsPaused
    {
        get; init;
    }
}
