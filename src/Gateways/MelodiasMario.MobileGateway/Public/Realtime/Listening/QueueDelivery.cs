using MelodiasMario.MobileGateway.Public.Realtime.Events;

namespace MelodiasMario.MobileGateway.Public.Realtime.Listening;

/// <summary>
/// Represents a delivery of a queue snapshot to a specific user, tracking the last published snapshot and its associated state.
/// </summary>
/// <param name="userId">The ID of the user to whom the queue snapshot is delivered.</param>
internal sealed class QueueDelivery(ulong userId)
{
    internal ulong UserId { get; } = userId;
    internal QueueSnapshotEvent? Published
    {
        get; set;
    }
}
