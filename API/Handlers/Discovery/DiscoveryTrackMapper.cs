using Lavalink4NET.Tracks;

namespace API.Handlers.Discovery;

internal static class DiscoveryTrackMapper
{
    /// <summary>Builds display metadata without exposing encoded source data.</summary>
    internal static object ToTrack(string id, string identifier)
        => ToTrack(id, Parse(identifier));

    internal static object ToTrack(string id, LavalinkTrack? track)
    {
        return new { Id = id, Title = track?.Title ?? "", Artist = track?.Author ?? "",
            Uri = track?.Uri?.ToString() ?? "", ThumbnailUrl = track?.ArtworkUri?.ToString(),
            DurationSeconds = track is null ? 0 : (int)Math.Clamp(track.Duration.TotalSeconds, 0, int.MaxValue) };
    }

    /// <summary>Decodes a persisted Lavalink source.</summary>
    internal static LavalinkTrack? Parse(string identifier)
    {
        try
        {
            return LavalinkTrack.Parse(identifier, null);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
