namespace MelodiasMario.MobileGateway.Public.Realtime.Events;

/// <summary>
/// Identifies the latest queue revision published to a subscribed client.
/// </summary>
/// <param name="GuildId">The Discord guild owning the queue.</param>
/// <param name="StreamVersion">The independently versioned queue revision.</param>
public sealed record QueueRevisionEvent(
    string GuildId,
    long StreamVersion
);
