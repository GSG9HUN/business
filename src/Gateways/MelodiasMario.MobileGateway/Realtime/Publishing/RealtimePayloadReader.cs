using System.Text.Json;

namespace MelodiasMario.MobileGateway.Realtime.Publishing;

/// <summary>
/// Reads explicitly supported fields from internal playback payloads.
/// </summary>
internal static class RealtimePayloadReader
{
    private const int MinimumVolume = 0;
    private const int MaximumVolume = 200;

    internal static int? ReadVolume(string? payloadJson)
    {
        if (string.IsNullOrWhiteSpace(payloadJson))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(payloadJson);

            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("volumePercent", out var property)
                || property.ValueKind != JsonValueKind.Number
                || !property.TryGetInt32(out var volumePercent))
            {
                return null;
            }

            return volumePercent is >= MinimumVolume and <= MaximumVolume
                ? volumePercent
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
