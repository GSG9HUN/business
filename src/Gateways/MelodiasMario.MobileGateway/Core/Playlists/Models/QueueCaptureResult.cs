namespace MelodiasMario.MobileGateway.Core.Playlists.Models;

/// <summary>Provides the ordered occurrences and summary or a rejection with an optional track number.</summary>
public sealed record QueueCaptureResult(
    string? ErrorCode,
    int? TrackNumber,
    int Duration,
    string? ArtworkUri,
    IReadOnlyList<QueueOccurrence> Occurrences
);
