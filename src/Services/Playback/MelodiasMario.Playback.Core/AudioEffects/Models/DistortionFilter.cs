namespace MelodiasMario.Playback.Core.AudioEffects.Models;

public sealed record DistortionFilter(float? SinOffset, float? SinScale, float? CosOffset, float? CosScale, float? TanOffset, float? TanScale, float? Offset, float? Scale);
