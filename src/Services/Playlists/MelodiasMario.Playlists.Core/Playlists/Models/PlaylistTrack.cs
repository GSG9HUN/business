namespace MelodiasMario.Playlists.Core.Playlists.Models;

/// <summary>
/// Stored track identity and order, independent of the playback SDK.
/// </summary>
public sealed record PlaylistTrack(
    long Id,
    long PlaylistId,
    int OrderNumber,
    string Source,
    string TrackIdentifier,
    string TrackUri);
