using System.Text.Json;
using MelodiasMario.MobileGateway.Constants;
using MelodiasMario.MobileGateway.Public.Realtime.Events;
using MelodiasMario.Playback.Contracts.Realtime;

namespace MelodiasMario.MobileGateway.Realtime.Publishing;

/// <summary>
/// Reads explicitly supported fields from internal playback payloads.
/// </summary>
internal static class RealtimePayloadReader
{
    private const string VolumeField = "volumePercent";

    /// <summary>Reads a volume only when the payload contains an accepted integer percentage.</summary>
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
                || !root.TryGetProperty(VolumeField, out var property)
                || property.ValueKind != JsonValueKind.Number
                || !property.TryGetInt32(out var volumePercent))
            {
                return null;
            }

            return volumePercent is >= AppConstants.MinimumVolumePercent and <= AppConstants.MaximumVolumePercent
                ? volumePercent
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal static PlaybackStateDeltaEvent? ReadPlaybackState(ulong guildId, string eventName, long version, long? streamVersion, string? payloadJson)
    {
        if (streamVersion is null or <= 0
            || string.IsNullOrWhiteSpace(payloadJson))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(payloadJson);

            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("playbackOperationId", out var operation)
                || operation.ValueKind != JsonValueKind.String
                || !operation.TryGetGuid(out var operationId)
                || operationId == Guid.Empty
                || !root.TryGetProperty("isPaused", out var paused)
                || paused.ValueKind is not (
                    JsonValueKind.True or JsonValueKind.False
                )
                || !root.TryGetProperty("positionSeconds", out var position)
                || position.ValueKind != JsonValueKind.Number
                || !position.TryGetInt32(out var positionSeconds)
                || positionSeconds < 0
                || !root.TryGetProperty("positionUpdatedAtUtc", out var updated)
                || updated.ValueKind != JsonValueKind.String
                || !updated.TryGetDateTimeOffset(out var updatedAtUtc))
            {
                return null;
            }

            var isPaused = paused.GetBoolean();

            if (eventName == PlaybackDeltaSources.PlaybackPaused && !isPaused || eventName == PlaybackDeltaSources.PlaybackResumed && isPaused)
            {
                return null;
            }

            return new PlaybackStateDeltaEvent(
                GuildId: guildId.ToString(),
                EventName: eventName,
                Version: version,
                StreamVersion: streamVersion.Value,
                PlaybackOperationId: operationId,
                IsPaused: isPaused,
                PositionSeconds: positionSeconds,
                PositionUpdatedAtUtc: updatedAtUtc
            );
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal static RepeatModeDeltaEvent? ReadRepeatMode(ulong guildId, long version, long? streamVersion, string? payloadJson)
    {
        if (streamVersion is null or <= 0 || string.IsNullOrWhiteSpace(payloadJson))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(payloadJson);

            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("isRepeating", out var repeating)
                || repeating.ValueKind is not (
                    JsonValueKind.True or JsonValueKind.False
                    )
                || !root.TryGetProperty("isRepeatingList", out var repeatingList)
                || repeatingList.ValueKind is not (
                    JsonValueKind.True or JsonValueKind.False
                    ))
            {
                return null;
            }

            var isRepeating = repeating.GetBoolean();
            var isRepeatingList = repeatingList.GetBoolean();

            if (isRepeating && isRepeatingList)
            {
                return null;
            }

            return new RepeatModeDeltaEvent(
                GuildId: guildId.ToString(),
                EventName: PlaybackDeltaSources.RepeatModeChanged,
                Version: version,
                StreamVersion: streamVersion.Value,
                IsRepeating: isRepeating,
                IsRepeatingList: isRepeatingList
            );
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
