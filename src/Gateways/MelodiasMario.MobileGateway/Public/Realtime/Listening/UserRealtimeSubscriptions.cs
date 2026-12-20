using System.Collections.Concurrent;

namespace MelodiasMario.MobileGateway.Public.Realtime.Listening;

/// <summary>
/// Represents a collection of user realtime subscriptions, allowing users to join and leave realtime connections and retrieve active users.
/// </summary>
public sealed class UserRealtimeSubscriptions
{
    private readonly ConcurrentDictionary<string, ulong>
        connections = new();

    /// <summary>
    /// Adds a connection to the collection of user realtime subscriptions with the provided connection ID and user ID.
    /// </summary>
    /// <param name="connectionId">The ID of the connection to add.</param>
    /// <param name="userId">The ID of the user associated with the connection.</param>
    public void Join(string connectionId, ulong userId)
    {
        connections[connectionId] = userId;
    }

    /// <summary>
    /// Removes a connection from the collection of user realtime subscriptions based on the provided connection ID.
    /// </summary>
    /// <param name="connectionId">The ID of the connection to remove.</param>
    public void Leave(string connectionId)
    {
        connections.TryRemove(connectionId, out _);
    }

    /// <summary>
    /// Retrieves an array of unique active user IDs from the collection of user realtime subscriptions.
    /// </summary>
    /// <returns>An array of unique active user IDs.</returns>
    public ulong[] ActiveUsers()
    {
        return connections.Values
            .Distinct()
            .ToArray();
    }
}
