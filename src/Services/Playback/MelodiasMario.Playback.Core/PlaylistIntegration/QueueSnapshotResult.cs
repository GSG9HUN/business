namespace MelodiasMario.Playback.Core.PlaylistIntegration;

public sealed record QueueSnapshotResult(
    string? ErrorCode, int? TrackNumber = null, long? PlaylistId = null, int Count = 0,
    int Duration = 0, string? ArtworkUri = null);
