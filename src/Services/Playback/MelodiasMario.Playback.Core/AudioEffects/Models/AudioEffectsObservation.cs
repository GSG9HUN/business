namespace MelodiasMario.Playback.Core.AudioEffects.Models;

public sealed record AudioEffectsObservation(PlaybackFilterState State, TimeSpan? Position = null, bool Paused = false);
