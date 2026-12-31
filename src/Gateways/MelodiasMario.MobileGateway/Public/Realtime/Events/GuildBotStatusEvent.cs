using System.Text.Json.Serialization;
using MelodiasMario.MobileGateway.Public.Responses.Guilds;

namespace MelodiasMario.MobileGateway.Public.Realtime.Events;

/// <summary>
/// Carries the guild bot status payload sent to authorized mobile realtime subscribers.
/// </summary>
/// <param name="GuildId">The guild id value for this operation.</param>
/// <param name="EventName">The event name value for this operation.</param>
/// <param name="UpdatedAtUtc">The updated at utc value for this operation.</param>
/// <param name="Snapshot">The snapshot value for this operation.</param>
/// <param name="Version">Outbox position for this guild.</param>
/// <param name="Reset">True for a new baseline that produces no notification.</param>
/// <param name="OriginOperationId">Mobile operation that produced the change, absent for independent updates.</param>
public sealed record GuildBotStatusEvent(
    string GuildId,
    string EventName,
    DateTimeOffset UpdatedAtUtc,
    GuildBotStatusResponse Snapshot,
    long Version = 0,
    bool Reset = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? OriginOperationId = null
);
