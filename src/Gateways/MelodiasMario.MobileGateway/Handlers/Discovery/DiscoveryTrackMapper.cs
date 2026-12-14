namespace MelodiasMario.MobileGateway.Handlers.Discovery;

internal static class DiscoveryTrackMapper
{
    internal static object ToTrack(string id, TrackMetadata? track)
    {
        return new
        {
            Id = id,
            Title = track?.Title ?? "",
            Artist = track?.Author ?? "",
            Uri = track?.Uri?.ToString() ?? "",
            ThumbnailUrl = track?.ArtworkUri?.ToString(),
            DurationSeconds = track is null ? 0 : (int)Math.Clamp(track.Duration.TotalSeconds, 0, int.MaxValue)
        };
    }

}
