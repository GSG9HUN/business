namespace MelodiasMario.Application.Playlists.Models;


/// <summary>Contains the provider metadata needed to display a saved track.</summary>
/// <param name="Title">The source title.</param>
/// <param name="Author">The source author.</param>
/// <param name="Duration">The source duration.</param>
public sealed record PlaylistTrackMetadata(string Title, string Author, TimeSpan Duration);
