using MelodiasMario.Playback.Core.AudioEffects.Internal;
using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Core.Playback;

namespace MelodiasMario.Playback.Core.AudioEffects.UseCases;

public sealed class SetKaraokeUseCase(
    GetAudioEffectsUseCase getAudioEffects,
    ApplyAudioEffectsUseCase applyAudioEffects)
{
    public Task<AudioEffectsResult> ExecuteAsync(
        PlaybackControlTarget target, string[] arguments, CancellationToken cancellationToken)
    {
        if (!AudioEffectParser.TryCreateAdvancedMutation(["karaoke", .. arguments], out var mutation))
        {
            return Task.FromResult(new AudioEffectsResult(AudioEffectsStatus.InvalidAdvanced));
        }

        if (mutation is null)
        {
            return getAudioEffects.ExecuteAsync(target, "karaoke", cancellationToken);
        }

        return applyAudioEffects.ExecuteAsync(target, "karaoke", mutation, null, cancellationToken);
    }
}
