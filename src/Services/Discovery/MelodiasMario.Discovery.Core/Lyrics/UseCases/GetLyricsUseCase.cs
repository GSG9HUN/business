namespace MelodiasMario.Discovery.Core.Lyrics.UseCases;

/// <summary>Resolves lyrics only for a captured playable track.</summary>
public sealed class GetLyricsUseCase(ILyricsProvider lyricsProvider)
{
    /// <summary>Skips empty track identities and propagates provider cancellation.</summary>
    public async Task<TrackLyrics?> ExecuteAsync(string? encoded, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(encoded))
        {
            return null;
        }

        return await lyricsProvider.GetLyricsAsync(encoded, cancellationToken);
    }
}
