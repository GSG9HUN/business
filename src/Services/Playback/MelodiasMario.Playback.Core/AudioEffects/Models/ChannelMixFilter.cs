namespace MelodiasMario.Playback.Core.AudioEffects.Models;

public sealed record ChannelMixFilter(float? LeftToLeft, float? LeftToRight, float? RightToLeft, float? RightToRight);
