namespace MelodiasMario.Playback.Core.AudioEffects.Models;

/// <summary>Presentation-neutral command result. A checkpoint failure does not invalidate a verified remote write.</summary>
public sealed record AudioEffectsResult(
    AudioEffectsStatus Status,
    string? Operation = null,
    PlaybackFilterState? State = null,
    float OutputPercent = 0,
    string? Name = null,
    IEnumerable<string>? Names = null,
    int Page = 1,
    Exception? Failure = null);
