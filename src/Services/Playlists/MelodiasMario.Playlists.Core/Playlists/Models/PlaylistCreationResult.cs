namespace MelodiasMario.Playlists.Core.Playlists.Models;

/// <summary>
/// Returns a normalized name and the durable ID only after successful creation.
/// </summary>
public sealed record PlaylistCreationResult(
    PlaylistCreationStatus Status,
    string PlaylistName,
    long? PlaylistId);
