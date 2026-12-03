namespace MelodiasMario.Application.Playlists.Models;


/// <summary>Contains the durable snapshot creation outcome and its response projection.</summary>
/// <param name="Status">The observed creation status.</param>
/// <param name="Id">The created identity, when committed.</param>
/// <param name="Name">The normalized playlist name.</param>
/// <param name="TrackCount">The number of committed source tracks.</param>
/// <param name="DurationSeconds">The saturated total duration.</param>
/// <param name="ArtworkUri">The first available source cover.</param>
/// <param name="TrackNumber">The one-based invalid track number, when applicable.</param>
public sealed record QueuePlaylistCreationResult(
    QueuePlaylistCreationStatus Status,
    long? Id = null,
    string? Name = null,
    int TrackCount = 0,
    int DurationSeconds = 0,
    string? ArtworkUri = null,
    int? TrackNumber = null
);
