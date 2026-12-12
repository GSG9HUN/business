using MelodiasMario.Playback.Core.AudioEffects.Models;

namespace MelodiasMario.Playback.Core.AudioEffects;

/// <summary>Normalizes effects and translates the established preset wire format.</summary>
public interface IAudioEffectCodec
{
    PlaybackFilterState Normalize(PlaybackFilterState state);
    PlaybackFilterState Deserialize(string definition);
    string Serialize(PlaybackFilterState state);
    bool Matches(PlaybackFilterState requested, PlaybackFilterState observed);
}
