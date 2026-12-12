namespace MelodiasMario.Playback.Core.Playback;

/// <summary>Unformatted result. Failures are for host diagnostics only.</summary>
public sealed record PlaybackControlOutcome(
    PlaybackControlStatus Status,
    CurrentTrackSnapshot? Track = null,
    float? VolumePercent = null,
    Exception? Failure = null)
{
    internal PlaybackOccurrence? Occurrence
    {
        get; init;
    }
    public bool WasClamped
    {
        get; init;
    }
}
