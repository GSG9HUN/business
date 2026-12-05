namespace MelodiasMario.Playlists.Core.Playlists.Models;

/// <summary>
/// Stored playlist metadata and track count.
/// </summary>
public sealed record PlaylistSummary(
    long Id,
    ulong GuildId,
    string Name,
    int TrackCount,
    string? ArtworkUri);
