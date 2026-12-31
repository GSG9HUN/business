using System.Text.Json;
using System.Text.Json.Nodes;

namespace MelodiasMario.Playback.Core.AudioEffects.Internal;

/// <summary>Stores EQ as half-decibel increments while keeping the remaining built-in and plugin filter JSON intact.</summary>
public static class AudioEffectsStorageCodec
{

    /// <summary>Schema version of custom presets with a dB-tagged EQ definition.</summary>
    public const int SchemaVersion = 2;

    private const string EmptyFilterDefinition = "{}";

    public static string CreateDefaultFilters() =>
        NormalizeDecibels(EmptyFilterDefinition);

    /// <summary>Normalizes a Lavalink filter map or an already tagged storage map to half-decibel storage.</summary>
    /// <param name="definitionJson">A filter-map JSON object; raw node responses use Lavalink gains.</param>
    /// <returns>A JSON object with equalizerUnit=dB and numeric gainDb fields, with no raw EQ gain fields.</returns>
    public static string NormalizeDecibels(string definitionJson)
    {
        var filters = JsonNode.Parse(definitionJson) as JsonObject
            ?? throw new JsonException("A filter object is required.");
        var hasUnit = filters.TryGetPropertyValue("equalizerUnit", out var unit);
        var decibelFormat = hasUnit && unit?.GetValue<string>() == "dB";

        if (hasUnit && !decibelFormat)
        {
            throw new JsonException("Unknown equalizer unit.");
        }

        if (filters["equalizer"] is { } equalizer)
        {
            if (equalizer is not JsonArray bands || bands.Count > 15)
            {
                throw new JsonException("Invalid equalizer bands.");
            }

            var indices = new HashSet<int>();

            foreach (var element in bands)
            {
                var band = element as JsonObject ?? throw new JsonException("A band object is required.");
                var index = band["band"]?.GetValue<int>() ?? throw new JsonException("A band index is required.");

                if (index is < 0 or > 14 || !indices.Add(index))
                {
                    throw new JsonException("Invalid or duplicate equalizer band.");
                }

                double decibels;

                if (decibelFormat)
                {
                    decibels = band["gainDb"]?.GetValue<double>() ?? throw new JsonException("Numeric dB gain is required.");

                    if (!EqualizerGainConverter.IsValidDecibelValue(decibels) || band.ContainsKey("gain"))
                    {
                        throw new JsonException("Invalid decibel band.");
                    }
                }
                else
                {
                    var gain = band["gain"]?.GetValue<float>() ?? throw new JsonException("Lavalink gain is required.");
                    decibels = EqualizerGainConverter.ToDecibels(gain);
                }

                band.Remove("gain");
                band["gainDb"] = decibels;
            }
        }

        filters["equalizerUnit"] = "dB";
        return filters.ToJsonString();
    }

    /// <summary>Decodes an explicitly tagged version-two preset to the raw Lavalink filter map.</summary>
    /// <param name="definitionJson">A half-decibel filter definition.</param>
    /// <returns>Lavalink JSON with gain fields and without the storage-only unit marker.</returns>
    public static string ToLavalinkFilters(string definitionJson)
    {
        var filters = JsonNode.Parse(NormalizeDecibels(definitionJson))!.AsObject();
        var original = JsonNode.Parse(definitionJson)!.AsObject();

        if (original["equalizerUnit"]?.GetValue<string>() != "dB")
        {
            throw new JsonException("A version-two preset requires explicit decibel units.");
        }

        if (filters["equalizer"] is JsonArray bands)
        {
            foreach (var element in bands)
            {
                var band = element!.AsObject();
                var decibels = band["gainDb"]!.GetValue<double>();
                band.Remove("gainDb");
                band["gain"] = EqualizerGainConverter.ToLavalinkGain(decibels);
            }
        }

        filters.Remove("equalizerUnit");
        return filters.ToJsonString();
    }
}
