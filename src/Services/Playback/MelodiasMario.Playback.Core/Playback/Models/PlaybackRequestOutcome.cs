namespace MelodiasMario.Playback.Core.Playback.Models;

/// <summary>Preserves host error mapping without sending duplicate validation or picker responses.</summary>
public sealed record PlaybackRequestOutcome(PlaybackStartResult Result, bool Notify = true, bool LoadFailed = false);
