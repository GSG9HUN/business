using System.Globalization;
using System.Text;
using System.Text.Json;
using MelodiasMario.Playback.Core.AudioEffects.Models;

namespace MelodiasMario.Playback.Core.AudioEffects.Internal;

internal static class CustomPresets
{
    /// <summary>Normalizes bounded, guild-local names without accepting separators or arbitrary JSON arguments.</summary>
    internal static bool TryNormalizePresetName(string value, out string name)
    {
        name = value.Normalize(NormalizationForm.FormKC)
            .Trim()
            .ToLowerInvariant();
        return name.Length is >= 1 and <= 32
            && name.All(character => char.IsLetterOrDigit(character) || character is '-' or '_');
    }

    /// <summary>Rejects incompatible, malformed, plugin-specific or out-of-range definitions before any player mutation.</summary>
    internal static bool TryReadCustomPreset(IAudioEffectCodec codec, int version, string definition, out PlaybackFilterState? snapshot)
    {
        snapshot = null;

        if (version is not (1 or AudioEffectsStorageCodec.SchemaVersion)
            || definition is not { Length: > 0 and <= 32768 })
        {
            return false;
        }

        try
        {
            if (version == 1)
            {
                // Check required band fields before SDK deserialization can default a missing number to zero.
                _ = AudioEffectsStorageCodec.NormalizeDecibels(definition);
            }

            var wireDefinition = version == AudioEffectsStorageCodec.SchemaVersion
                ? AudioEffectsStorageCodec.ToLavalinkFilters(definition) : definition;
            var filters = codec.Deserialize(wireDefinition);

            if (!IsValidCustomState(filters))
            {
                return false;
            }

            snapshot = codec.Normalize(filters);
            return true;
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or InvalidOperationException or FormatException)
        {
            return false;
        }
    }

    /// <summary>Validates decoded built-in effect definitions using the same ranges as the command surface.</summary>
    internal static bool IsValidCustomState(PlaybackFilterState filters)
    {
        if (filters.AdditionalFilters is { Count: > 0 }
            || (filters.Volume is { } volume
                && (!float.IsFinite(volume)
                    || !AudioEffectParser.InRange(volume, 0, 1))))
        {
            return false;
        }

        if (filters.Equalizer is { } bands)
        {
            if (bands.IsDefault
                || bands.Length > 15
                || bands.Select(band => band.Band)
                    .Distinct()
                    .Count() != bands.Length
                || bands.Any(band => band.Band is < 0 or > 14
                    || !float.IsFinite(band.Gain)
                    || !AudioEffectParser.InRange(band.Gain, -0.25, 1)))
            {
                return false;
            }
        }

        var checks = new List<string[]>();

        if (filters.Timescale is { } timescale)
        {
            if (!float.IsFinite(timescale.Speed ?? 1f)
                || !AudioEffectParser.InRange(timescale.Speed ?? 1f, 0.5, 2)
                || !float.IsFinite(timescale.Pitch ?? 1f)
                || !AudioEffectParser.InRange(timescale.Pitch ?? 1f, 0.5, 2))
            {
                return false;
            }

            checks.Add(["rate", PresetNumber(timescale.Rate ?? 1f)]);
        }

        if (filters.Karaoke is { } karaoke)
        {
            checks.Add(["karaoke", PresetNumber(karaoke.Level ?? 1f), PresetNumber(karaoke.MonoLevel ?? 1f), PresetNumber(karaoke.FilterBand ?? 220f), PresetNumber(karaoke.FilterWidth ?? 100f)]);
        }

        if (filters.Rotation is { } rotation)
        {
            checks.Add(["rotation", PresetNumber(rotation.Frequency ?? 0f)]);
        }

        if (filters.ChannelMix is { } mix)
        {
            checks.Add(["channelmix", PresetNumber(mix.LeftToLeft ?? 1f), PresetNumber(mix.LeftToRight ?? 0f), PresetNumber(mix.RightToLeft ?? 0f), PresetNumber(mix.RightToRight ?? 1f)]);
        }

        if (filters.LowPass is { } lowPass)
        {
            checks.Add(["lowpass", PresetNumber(lowPass.SmoothingFactor ?? 0f)]);
        }

        if (filters.Tremolo is { } tremolo)
        {
            checks.Add(["tremolo", PresetNumber(tremolo.Frequency ?? 2f), PresetNumber(tremolo.Depth ?? 0.5f)]);
        }

        if (filters.Vibrato is { } vibrato)
        {
            checks.Add(["vibrato", PresetNumber(vibrato.Frequency ?? 2f), PresetNumber(vibrato.Depth ?? 0.5f)]);
        }

        if (filters.Distortion is { } distortion)
        {
            checks.Add(["distortion", PresetNumber(distortion.SinOffset ?? 0f), PresetNumber(distortion.SinScale ?? 1f),
                PresetNumber(distortion.CosOffset ?? 0f), PresetNumber(distortion.CosScale ?? 1f), PresetNumber(distortion.TanOffset ?? 0f),
                PresetNumber(distortion.TanScale ?? 1f), PresetNumber(distortion.Offset ?? 0f), PresetNumber(distortion.Scale ?? 1f)]);
        }

        return checks.All(check => AudioEffectParser.TryCreateAdvancedMutation(check, out _));
    }

    /// <summary>Preserves numeric precision while validating a stored definition.</summary>
    private static string PresetNumber(float value) => value.ToString("R", CultureInfo.InvariantCulture);
}
