namespace MelodiasMario.Discovery.Core.Lyrics;

/// <summary>Looks up a playable encoded track using a read-only provider.</summary>
public interface ILyricsProvider
{
    Task<string?> GetTextAsync(string encoded, CancellationToken cancellationToken);
}
