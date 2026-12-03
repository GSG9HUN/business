namespace MelodiasMario.Application.Playlists.Models;


/// <summary>Contains decoded track identity and display values needed to validate a queue snapshot.</summary>
/// <param name="Uri">The canonical source URL.</param>
/// <param name="DurationSeconds">Nonnegative whole duration seconds, saturated to an integer.</param>
/// <param name="ArtworkUri">The optional source cover URL.</param>
public sealed record PlaylistSnapshotTrack(string Uri, int DurationSeconds, string? ArtworkUri);
