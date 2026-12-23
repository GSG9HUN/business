namespace MelodiasMario.Playlists.Persistence.Messaging;

/// <summary>
/// Represents an entry in the playlist outbox, containing the version, playlist ID, and event name.
/// </summary>
/// <param name="Version">The version of the playlist event.</param>
/// <param name="PlaylistId">The ID of the playlist.</param>
/// <param name="EventName">The name of the event.</param>
public sealed record PlaylistOutboxEntry(long Version, long PlaylistId, string EventName);
