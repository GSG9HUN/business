using MelodiasMario.Playback.Core.AudioEffects.Internal;
using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Core.Playback;

namespace MelodiasMario.Playback.Core.AudioEffects.UseCases;

public sealed class SetPitchUseCase(
    GetAudioEffectsUseCase getAudioEffects,
    ApplyAudioEffectsUseCase applyAudioEffects)
{
    public Task<AudioEffectsResult> ExecuteAsync(
        PlaybackControlTarget target, string? value, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return getAudioEffects.ExecuteAsync(target, "pitch", cancellationToken);
        }

        var mutation = AudioEffectParser.Timescale("pitch", value);
        if (mutation is null)
        {
            return Task.FromResult(new AudioEffectsResult(AudioEffectsStatus.InvalidParameter));
        }

        return applyAudioEffects.ExecuteAsync(target, "pitch", mutation, null, cancellationToken);
    }
}
