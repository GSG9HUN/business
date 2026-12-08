namespace MelodiasMario.Playlists.Core.Playlists.Models;

/// <summary>Opaque provider data ready to persist in source order.</summary>
public sealed record PlaylistTrackInput(string Source, string TrackIdentifier, string TrackUri);
