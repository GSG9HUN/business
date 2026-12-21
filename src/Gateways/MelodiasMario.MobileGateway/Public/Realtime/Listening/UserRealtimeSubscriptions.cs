using System.Collections.Concurrent;

namespace MelodiasMario.MobileGateway.Public.Realtime.Listening;

/// <summary>
/// Represents a collection of user realtime subscriptions, allowing users to join and leave realtime connections and retrieve active users.
/// </summary>
public sealed class UserRealtimeSubscriptions
{
    private readonly ConcurrentDictionary<string, (ulong UserId, HashSet<RealtimeTopic> Topics)>
        connections = new();

    /// <summary>
    /// Adds a connection to the collection of user realtime subscriptions with the provided connection ID and user ID.
    /// </summary>
    /// <param name="connectionId">The ID of the connection to add.</param>
    /// <param name="userId">The ID of the user associated with the connection.</param>
    /// <param name="topics">Requested account streams.</param>
    public void Join(string connectionId, ulong userId, IEnumerable<RealtimeTopic>? topics = null)
    {
        connections[connectionId] = (userId, (topics ?? Enum.GetValues<RealtimeTopic>()).ToHashSet());
    }

    /// <summary>
    /// Removes a connection from the collection of user realtime subscriptions based on the provided connection ID.
    /// </summary>
    /// <param name="connectionId">The ID of the connection to remove.</param>
    public void Leave(string connectionId)
    {
        connections.TryRemove(connectionId, out _);
    }

    internal int ConnectionCount(ulong userId, RealtimeTopic topic) =>
        connections.Values.Count(connection => connection.UserId == userId && connection.Topics.Contains(topic));

    /// <summary>
    /// Retrieves an array of unique active user IDs from the collection of user realtime subscriptions.
    /// </summary>
    /// <param name="topic">Optional account stream filter.</param>
    /// <returns>An array of unique active user IDs.</returns>
    public ulong[] ActiveUsers(RealtimeTopic? topic = null)
    {
        return connections.Values
            .Where(connection => topic is null || connection.Topics.Contains(topic.Value))
            .Select(connection => connection.UserId)
            .Distinct()
            .ToArray();
    }
}
