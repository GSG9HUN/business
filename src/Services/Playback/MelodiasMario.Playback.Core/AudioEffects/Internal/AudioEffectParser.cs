using System.Collections.Immutable;
using System.Globalization;
using MelodiasMario.Playback.Core.AudioEffects.Models;

namespace MelodiasMario.Playback.Core.AudioEffects.Internal;

internal static class AudioEffectParser
{
    internal static Func<PlaybackFilterState, PlaybackFilterState>? Bass(string level)
    {
        var gain = level.Trim().ToLowerInvariant() switch
        {
            "off" => 0f,
            "low" => 0.10f,
            "medium" => 0.18f,
            "high" => 0.25f,
            _ => -1f
        };

        return gain < 0 ? null : current => current with { Equalizer = BuiltInPresets.BassBands(gain) };
    }

    internal static Func<PlaybackFilterState, PlaybackFilterState>? Timescale(string operation, string multiplier)
    {
        if (!double.TryParse(multiplier.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsed)
            || !double.IsFinite(parsed)
            || parsed < 0.5
            || parsed > 2)
        {
            return null;
        }

        var value = (float)parsed;
        return current =>
        {
            var timescale = current.Timescale ?? new TimescaleFilter(1f, 1f, 1f);
            timescale = operation == "speed" ? timescale with
            {
                Speed = value
            } : timescale with
            {
                Pitch = value
            };
            return current with
            {
                Timescale = timescale
            };
        };
    }

    /// <summary>Builds a complete validated mutation without touching a player; invalid batches expose no partial mutation.</summary>
    internal static bool TryCreateMobileMutation(
        string[] commands,
        out Func<PlaybackFilterState, PlaybackFilterState>? combinedMutation)
    {
        combinedMutation = null;

        var mutations = new List<Func<PlaybackFilterState, PlaybackFilterState>>();

        foreach (var command in commands)
        {
            var parts = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            Func<PlaybackFilterState, PlaybackFilterState>? mutation = null;

            if (parts.Length > 1 && parts[0] == "advanced")
            {
                TryCreateAdvancedMutation(parts.Skip(1).ToArray(), out mutation);
            }
            else if (parts.Length == 2 && parts[0] == "bass")
            {
                mutation = Bass(parts[1]);
            }
            else if (parts.Length == 2 && parts[0] is "speed" or "pitch")
            {
                mutation = Timescale(parts[0], parts[1]);
            }

            if (mutation is null)
            {
                return false;
            }

            mutations.Add(mutation);
        }

        combinedMutation = current =>
        {
            foreach (var mutation in mutations)
            {
                current = mutation(current);
            }

            return current;
        };
        return true;
    }

    /// <summary>Validates one bounded advanced effect operation without mutating SDK or persisted state.</summary>
    internal static bool TryCreateAdvancedMutation(
        IReadOnlyList<string> arguments,
        out Func<PlaybackFilterState, PlaybackFilterState>? mutation)
    {
        mutation = null;

        if (arguments.Count == 0)
        {
            return false;
        }

        var effect = arguments[0].ToLowerInvariant() switch
        {
            "equalizer" => "eq",
            "channel-mix" => "channelmix",
            "low-pass" => "lowpass",
            var name => name
        };

        var decibelEqualizer = effect == "eqdb";

        if (decibelEqualizer)
        {
            effect = "eq";
        }

        if (effect is not ("eq" or "rate" or "karaoke" or "rotation" or "channelmix"
            or "lowpass" or "tremolo" or "vibrato" or "distortion"))
        {
            return false;
        }

        if (arguments.Count == 1)
        {
            return true;
        }

        if (arguments.Count == 2
            && arguments[1].ToLowerInvariant() is "off" or "false")
        {
            mutation = current => effect switch
            {
                "eq" => current with { Equalizer = null },
                "rate" => current with
                {
                    Timescale = (current.Timescale ?? new TimescaleFilter(1f, 1f, 1f)) with
                    {
                        Rate = 1f
                    }
                },
                "karaoke" => current with { Karaoke = null },
                "rotation" => current with { Rotation = null },
                "channelmix" => current with { ChannelMix = null },
                "lowpass" => current with { LowPass = null },
                "tremolo" => current with { Tremolo = null },
                "vibrato" => current with { Vibrato = null },
                _ => current with { Distortion = null }
            };
            return true;
        }

        if (effect == "karaoke"
            && arguments.Count == 2
            && arguments[1].ToLowerInvariant() is "on" or "true")
        {
            mutation = current => current with { Karaoke = new KaraokeFilter(1f, 1f, 220f, 100f) };
            return true;
        }

        var parsedValues = new double[arguments.Count - 1];

        for (var index = 0; index < parsedValues.Length; index++)
        {
            if (!double.TryParse(arguments[index + 1], NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out var value)
                || !double.IsFinite(value)
                || value < -20000
                || value > 20000)
            {
                return false;
            }

            parsedValues[index] = value;
        }

        var valid = effect switch
        {
            "eq" => parsedValues.Length == 2 && InRange(parsedValues[0], 0, 14)
                && parsedValues[0] == Math.Truncate(parsedValues[0])
                && (decibelEqualizer
                    ? InRange(parsedValues[1], -12, 12) && parsedValues[1] == Math.Truncate(parsedValues[1])
                    : InRange(parsedValues[1], -0.25, 1)),
            "rate" => parsedValues.Length == 1 && InRange(parsedValues[0], 0.5, 2),
            "karaoke" => parsedValues.Length == 4 && InRange(parsedValues[0], 0, 1) && InRange(parsedValues[1], 0, 1)
                && InRange(parsedValues[2], 20, 20000) && InRange(parsedValues[3], 1, 20000),
            "rotation" => parsedValues.Length == 1 && InRange(parsedValues[0], -1, 1),
            "channelmix" => parsedValues.Length == 4 && parsedValues.All(value => InRange(value, 0, 1)),
            "lowpass" => parsedValues.Length == 1 && InRange(parsedValues[0], 1.01, 100),
            "tremolo" => parsedValues.Length == 2 && InRange(parsedValues[0], 0.1, 20) && InRange(parsedValues[1], 0.01, 1),
            "vibrato" => parsedValues.Length == 2 && InRange(parsedValues[0], 0.1, 14) && InRange(parsedValues[1], 0.01, 1),
            "distortion" => parsedValues.Length == 8
                && InRange(parsedValues[0], -1, 1) && InRange(parsedValues[2], -1, 1)
                && InRange(parsedValues[4], -1, 1) && InRange(parsedValues[6], -1, 1)
                && InRange(parsedValues[1], 0, 2) && InRange(parsedValues[3], 0, 2)
                && InRange(parsedValues[5], 0, 2) && InRange(parsedValues[7], 0, 2),
            _ => false
        };

        if (!valid)
        {
            return false;
        }

        var values = parsedValues.Select(value => (float)value)
            .ToArray();

        if (decibelEqualizer)
        {
            values[1] = EqualizerGainConverter.ToLavalinkGain((int)parsedValues[1]);
        }

        mutation = current => effect switch
        {
            "eq" => current with
            {
                Equalizer = (current.Equalizer ?? []).Where(band => band.Band != (int)values[0])
                    .Append(new EqualizerBand((int)values[0], values[1]))
                    .OrderBy(band => band.Band)
                    .ToImmutableArray()
            },
            "rate" => current with
            {
                Timescale = (current.Timescale ?? new TimescaleFilter(1f, 1f, 1f)) with
                {
                    Rate = values[0]
                }
            },
            "karaoke" => current with { Karaoke = new KaraokeFilter(values[0], values[1], values[2], values[3]) },
            "rotation" => current with { Rotation = new RotationFilter(values[0]) },
            "channelmix" => current with { ChannelMix = new ChannelMixFilter(values[0], values[1], values[2], values[3]) },
            "lowpass" => current with { LowPass = new LowPassFilter(values[0]) },
            "tremolo" => current with { Tremolo = new TremoloFilter(values[0], values[1]) },
            "vibrato" => current with { Vibrato = new VibratoFilter(values[0], values[1]) },
            _ => current with
            {
                Distortion = new DistortionFilter(values[0], values[1], values[2], values[3],
                    values[4], values[5], values[6], values[7])
            }
        };
        return true;
    }

    /// <summary>Checks an inclusive application range after finite invariant parsing.</summary>
    internal static bool InRange(double value, double minimum, double maximum) => value >= minimum && value <= maximum;
}
