namespace MelodiasMario.MobileGateway.Core.Playlists.Models;

/// <summary>Combines the capture summary with the catalog outcome without exposing encoded tracks.</summary>
public sealed record QueuePlaylistResult(
    long? PlaylistId,
    string? ErrorCode,
    int? TrackNumber,
    int TrackCount,
    int Duration,
    string? ArtworkUri
);
