using System.Collections.Immutable;
using MelodiasMario.Playback.Core.AudioEffects.Models;

namespace MelodiasMario.Playback.Core.AudioEffects.Internal;

internal static class BuiltInPresets
{
    internal static readonly ImmutableArray<string> Names =
        ["flat", "bass-light", "bass-heavy", "nightcore", "slowed", "karaoke", "rotation", "mono", "soft"];

    /// <summary>Creates conservative named presets; preset selection replaces the whole map and never changes output volume.</summary>
    internal static PlaybackFilterState? CreatePreset(string name)
    {
        PlaybackFilterState? filters = name switch
        {
            "flat" => new(),
            "bass-light" => new() { Equalizer = BassBands(0.10f) },
            "bass-heavy" => new() { Equalizer = BassBands(0.25f), Volume = 0.85f },
            "nightcore" => new() { Timescale = new TimescaleFilter(1.15f, 1.15f, 1f) },
            "slowed" => new() { Timescale = new TimescaleFilter(0.85f, 0.9f, 1f) },
            "karaoke" => new() { Karaoke = new KaraokeFilter(1f, 1f, 220f, 100f) },
            "rotation" => new() { Rotation = new RotationFilter(0.2f) },
            "mono" => new() { ChannelMix = new ChannelMixFilter(0.5f, 0.5f, 0.5f, 0.5f) },
            "soft" => new() { LowPass = new LowPassFilter(20f) },
            _ => null
        };
        return filters;
    }

    /// <summary>Builds a bounded low-frequency curve without introducing an unrelated filter.</summary>
    internal static ImmutableArray<EqualizerBand>? BassBands(float gain)
    {
        if (gain == 0)
        {
            return null;
        }

        var factors = new[] { .6f, 1f, 1f, .8f, .4f, .15f };
        return factors.Select((factor, band) => new EqualizerBand(
                band, EqualizerGainConverter.ToLavalinkGain(EqualizerGainConverter.ToDecibels(gain * factor))))
            .ToImmutableArray();
    }
}
