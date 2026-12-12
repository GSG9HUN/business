namespace MelodiasMario.Playback.Contracts.PlaybackSnapshot.V1;

/// <summary>Display data only. Live streams have no finite duration.</summary>
public sealed record PlaybackTrack(
    string Author,
    string Title,
    long PositionMilliseconds,
    long? DurationMilliseconds,
    float VolumePercent);
