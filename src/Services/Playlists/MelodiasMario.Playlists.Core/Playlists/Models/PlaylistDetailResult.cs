namespace MelodiasMario.Playlists.Core.Playlists.Models;

/// <summary>
/// Contains the ordered persisted tracks of a playlist, including an empty playlist.
/// </summary>
public sealed record PlaylistDetailResult(
    PlaylistDetailStatus Status,
    string PlaylistName,
    IReadOnlyList<PlaylistTrack> Tracks);
