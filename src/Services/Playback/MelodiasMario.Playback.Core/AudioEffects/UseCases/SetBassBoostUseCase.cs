using MelodiasMario.Playback.Core.AudioEffects.Internal;
using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Core.Playback;

namespace MelodiasMario.Playback.Core.AudioEffects.UseCases;

public sealed class SetBassBoostUseCase(
    GetAudioEffectsUseCase getAudioEffects,
    ApplyAudioEffectsUseCase applyAudioEffects)
{
    public Task<AudioEffectsResult> ExecuteAsync(
        PlaybackControlTarget target, string? value, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return getAudioEffects.ExecuteAsync(target, "show", cancellationToken);
        }

        var mutation = AudioEffectParser.Bass(value);
        if (mutation is null)
        {
            return Task.FromResult(new AudioEffectsResult(AudioEffectsStatus.InvalidBass));
        }

        return applyAudioEffects.ExecuteAsync(target, "bassboost", mutation, null, cancellationToken);
    }
}
