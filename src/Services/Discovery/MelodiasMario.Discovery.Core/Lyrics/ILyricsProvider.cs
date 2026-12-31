namespace MelodiasMario.Discovery.Core.Lyrics;

/// <summary>Looks up a playable encoded track using a read-only provider.</summary>
public interface ILyricsProvider
{
    /// <summary>Returns readable lyrics and any complete line timing, or null when unavailable.</summary>
    Task<TrackLyrics?> GetLyricsAsync(string encoded, CancellationToken cancellationToken);
}
