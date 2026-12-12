using System.Collections.Immutable;
using System.Text.Json;

namespace MelodiasMario.Playback.Core.AudioEffects.Models;

/// <summary>Immutable filter snapshot. Filter volume is independent of player output volume.</summary>
public sealed record PlaybackFilterState
{
    public float? Volume
    {
        get; init;
    }
    public ImmutableArray<EqualizerBand>? Equalizer
    {
        get; init;
    }
    public ImmutableDictionary<string, JsonElement>? AdditionalFilters
    {
        get; init;
    }
    public TimescaleFilter? Timescale
    {
        get; init;
    }
    public KaraokeFilter? Karaoke
    {
        get; init;
    }
    public RotationFilter? Rotation
    {
        get; init;
    }
    public ChannelMixFilter? ChannelMix
    {
        get; init;
    }
    public LowPassFilter? LowPass
    {
        get; init;
    }
    public TremoloFilter? Tremolo
    {
        get; init;
    }
    public VibratoFilter? Vibrato
    {
        get; init;
    }
    public DistortionFilter? Distortion
    {
        get; init;
    }

    public IEnumerable<string> ConfiguredNames()
    {
        if (Volume is not null)
        {
            yield return "volume";
        }

        if (Equalizer is not null)
        {
            yield return "equalizer";
        }

        if (Timescale is not null)
        {
            yield return "timescale";
        }

        if (Karaoke is not null)
        {
            yield return "karaoke";
        }

        if (Rotation is not null)
        {
            yield return "rotation";
        }

        if (ChannelMix is not null)
        {
            yield return "channelMix";
        }

        if (LowPass is not null)
        {
            yield return "lowPass";
        }

        if (Tremolo is not null)
        {
            yield return "tremolo";
        }

        if (Vibrato is not null)
        {
            yield return "vibrato";
        }

        if (Distortion is not null)
        {
            yield return "distortion";
        }
    }
}
