namespace MelodiasMario.Playlists.Contracts.Realtime;

/// <summary>
/// Represents an envelope for a playlist event, containing the version, playlist ID, and event name.
/// </summary>
/// <param name="Version">The version of the playlist event.</param>
/// <param name="PlaylistId">The ID of the playlist.</param>
/// <param name="EventName">The name of the event.</param>
/// <param name="OriginOperationId">Mobile operation that produced this playlist change, when available.</param>
public sealed record PlaylistEventEnvelope(
    long Version,
    long PlaylistId,
    string EventName,
    string? OriginOperationId = null
);
