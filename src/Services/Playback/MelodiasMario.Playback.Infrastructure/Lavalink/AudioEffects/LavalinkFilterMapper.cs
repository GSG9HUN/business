using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lavalink4NET.Filters;
using Lavalink4NET.Players;
using Lavalink4NET.Protocol.Models.Filters;
using MelodiasMario.Playback.Core.AudioEffects;
using MelodiasMario.Playback.Core.AudioEffects.Internal;
using MelodiasMario.Playback.Core.AudioEffects.Models;

namespace MelodiasMario.Playback.Infrastructure.Lavalink.AudioEffects;

/// <summary>Maps neutral values through the SDK and compares wire values before storage rounding.</summary>
public sealed class LavalinkFilterMapper : IAudioEffectCodec
{
    private static readonly JsonSerializerOptions PresetOptions = new()
    {
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow
    };

    public PlaybackFilterState Normalize(PlaybackFilterState state) => Snapshot(ToWire(state));

    public PlaybackFilterState Deserialize(string definition) =>
        FromWire(JsonSerializer.Deserialize<PlayerFilterMapModel>(definition, PresetOptions)
            ?? throw new JsonException("A filter object is required."));

    public string Serialize(PlaybackFilterState state) =>
        AudioEffectsStorageCodec.NormalizeDecibels(JsonSerializer.Serialize(ToWire(state)));

    public bool Matches(PlaybackFilterState requested, PlaybackFilterState observed) =>
        JsonNode.DeepEquals(JsonSerializer.SerializeToNode(ToWire(Normalize(requested))),
            JsonSerializer.SerializeToNode(ToWire(Normalize(observed))));

    private static PlaybackFilterState FromWire(PlayerFilterMapModel source) => new()
    {
        Volume = source.Volume,
        Equalizer = source.Equalizer?.Select(band => band is null
            ? throw new JsonException("Missing equalizer band.")
            : new EqualizerBand(band.Band, band.Gain)).ToImmutableArray(),
        AdditionalFilters = source.AdditionalFilters?.ToImmutableDictionary(),
        Timescale = source.Timescale is { } timescale
            ? new TimescaleFilter(timescale.Speed, timescale.Pitch, timescale.Rate) : null,
        Karaoke = source.Karaoke is { } karaoke
            ? new KaraokeFilter(karaoke.Level, karaoke.MonoLevel, karaoke.FilterBand, karaoke.FilterWidth) : null,
        Rotation = source.Rotation is { } rotation
            ? new RotationFilter(rotation.Frequency) : null,
        ChannelMix = source.ChannelMix is { } channelMix
            ? new ChannelMixFilter(channelMix.LeftToLeft, channelMix.LeftToRight, channelMix.RightToLeft, channelMix.RightToRight) : null,
        LowPass = source.LowPass is { } lowPass
            ? new LowPassFilter(lowPass.SmoothingFactor) : null,
        Tremolo = source.Tremolo is { } tremolo
            ? new TremoloFilter(tremolo.Frequency, tremolo.Depth) : null,
        Vibrato = source.Vibrato is { } vibrato
            ? new VibratoFilter(vibrato.Frequency, vibrato.Depth) : null,
        Distortion = source.Distortion is { } distortion
            ? new DistortionFilter(distortion.SinOffset, distortion.SinScale, distortion.CosOffset, distortion.CosScale, distortion.TanOffset, distortion.TanScale, distortion.Offset, distortion.Scale) : null,
    };

    internal static PlayerFilterMapModel ToWire(PlaybackFilterState source) => new()
    {
        Volume = source.Volume,
        Equalizer = source.Equalizer?.Select(band => band is null
            ? throw new JsonException("Missing equalizer band.")
            : new EqualizerBandModel(band.Band, band.Gain)).ToImmutableArray(),
        AdditionalFilters = source.AdditionalFilters,
        Timescale = source.Timescale is { } timescale
            ? new TimescaleFilterModel(timescale.Speed, timescale.Pitch, timescale.Rate) : null,
        Karaoke = source.Karaoke is { } karaoke
            ? new KaraokeFilterModel(karaoke.Level, karaoke.MonoLevel, karaoke.FilterBand, karaoke.FilterWidth) : null,
        Rotation = source.Rotation is { } rotation
            ? new RotationFilterModel(rotation.Frequency) : null,
        ChannelMix = source.ChannelMix is { } channelMix
            ? new ChannelMixFilterModel(channelMix.LeftToLeft, channelMix.LeftToRight, channelMix.RightToLeft, channelMix.RightToRight) : null,
        LowPass = source.LowPass is { } lowPass
            ? new LowPassFilterModel(lowPass.SmoothingFactor) : null,
        Tremolo = source.Tremolo is { } tremolo
            ? new TremoloFilterModel(tremolo.Frequency, tremolo.Depth) : null,
        Vibrato = source.Vibrato is { } vibrato
            ? new VibratoFilterModel(vibrato.Frequency, vibrato.Depth) : null,
        Distortion = source.Distortion is { } distortion
            ? new DistortionFilterModel(distortion.SinOffset, distortion.SinScale, distortion.CosOffset, distortion.CosScale, distortion.TanOffset, distortion.TanScale, distortion.Offset, distortion.Scale) : null,
    };

    /// <summary>Preserves plugin filter values when the SDK commits the complete built-in filter map.</summary>
    private sealed class PluginFilterOptions(IDictionary<string, JsonElement> filters) : IFilterOptions
    {

        /// <inheritdoc />
        public bool IsDefault => filters.Count == 0;

        /// <inheritdoc />
        public void Apply(ref PlayerFilterMapModel model)
        {
            model = model with
            {
                AdditionalFilters = filters
            };
        }
    }

    /// <summary>Copies all filter state, including plugin JSON values, into immutable snapshot containers.</summary>
    internal static PlaybackFilterState Snapshot(PlayerFilterMapModel model)
    {
        var normalized = new PlayerFilterMapModel();

        foreach (var (_, option) in Options(model))
        {
            if (!option.IsDefault)
            {
                option.Apply(ref normalized);
            }
        }

        var additional = model.AdditionalFilters is { Count: > 0 } pluginFilters
            ? pluginFilters.ToImmutableDictionary(item => item.Key, item => item.Value.Clone(), StringComparer.Ordinal)
            : null;
        return FromWire(normalized with
        {
            AdditionalFilters = additional
        });
    }

    /// <summary>Maps protocol filter values to immutable SDK options while preserving every unrelated built-in setting.</summary>
    private static IEnumerable<(string Name, IFilterOptions Option)> Options(PlayerFilterMapModel model)
    {
        if (model.Volume is { } volume)
        {
            yield return ("volume", new VolumeFilterOptions(volume));
        }

        if (model.Equalizer is { } bands && !bands.IsDefaultOrEmpty)
        {
            var equalizer = Equalizer.CreateBuilder();

            foreach (var band in bands)
            {
                equalizer[band.Band] = band.Gain;
            }

            yield return ("equalizer", new EqualizerFilterOptions(equalizer.Build()));
        }

        if (model.Timescale is { } timescale)
        {
            yield return ("timescale", new TimescaleFilterOptions(timescale.Speed, timescale.Pitch, timescale.Rate));
        }

        if (model.Karaoke is { } karaoke)
        {
            yield return ("karaoke", new KaraokeFilterOptions(karaoke.Level, karaoke.MonoLevel, karaoke.FilterBand, karaoke.FilterWidth));
        }

        if (model.Rotation is { } rotation)
        {
            yield return ("rotation", new RotationFilterOptions(rotation.Frequency));
        }

        if (model.ChannelMix is { } mix)
        {
            yield return ("channelMix", new ChannelMixFilterOptions(mix.LeftToLeft, mix.LeftToRight, mix.RightToLeft, mix.RightToRight));
        }

        if (model.LowPass is { } lowPass)
        {
            yield return ("lowPass", new LowPassFilterOptions(lowPass.SmoothingFactor));
        }

        if (model.Tremolo is { } tremolo)
        {
            yield return ("tremolo", new TremoloFilterOptions(tremolo.Frequency, tremolo.Depth));
        }

        if (model.Vibrato is { } vibrato)
        {
            yield return ("vibrato", new VibratoFilterOptions(vibrato.Frequency, vibrato.Depth));
        }

        if (model.Distortion is { } distortion)
        {
            yield return ("distortion", new DistortionFilterOptions(
                distortion.SinOffset, distortion.SinScale, distortion.CosOffset, distortion.CosScale,
                distortion.TanOffset, distortion.TanScale, distortion.Offset, distortion.Scale));
        }
    }

    /// <summary>Stages a complete snapshot in the SDK without sending a request or changing player output volume.</summary>
    internal static void ApplyToSdk(IPlayerFilters filters, PlaybackFilterState snapshot)
    {
        filters.Clear();

        foreach (var (_, option) in Options(ToWire(snapshot)))
        {
            switch (option)
            {
                case VolumeFilterOptions volume:
                    filters.Volume = volume;
                    break;
                case EqualizerFilterOptions equalizer:
                    filters.Equalizer = equalizer;
                    break;
                case TimescaleFilterOptions timescale:
                    filters.Timescale = timescale;
                    break;
                case KaraokeFilterOptions karaoke:
                    filters.Karaoke = karaoke;
                    break;
                case RotationFilterOptions rotation:
                    filters.Rotation = rotation;
                    break;
                case ChannelMixFilterOptions mix:
                    filters.ChannelMix = mix;
                    break;
                case LowPassFilterOptions lowPass:
                    filters.LowPass = lowPass;
                    break;
                case TremoloFilterOptions tremolo:
                    filters.Tremolo = tremolo;
                    break;
                case VibratoFilterOptions vibrato:
                    filters.Vibrato = vibrato;
                    break;
                case DistortionFilterOptions distortion:
                    filters.Distortion = distortion;
                    break;
            }
        }

        if (snapshot.AdditionalFilters is { Count: > 0 } additional)
        {
            filters.SetFilter(new PluginFilterOptions(additional));
        }
    }
}
