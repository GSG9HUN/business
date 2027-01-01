namespace MelodiasMario.Discovery.Core.Lyrics.UseCases;

/// <summary>Resolves lyrics only for a captured playable track.</summary>
public sealed class GetLyricsUseCase(ILyricsProvider lyricsProvider)
{
    private const int MinimumSynchronizedLines = 2;

    /// <summary>Skips empty track identities and propagates provider cancellation.</summary>
    public async Task<TrackLyrics?> ExecuteAsync(string? encoded, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(encoded))
        {
            return null;
        }

        var lyrics = await lyricsProvider.GetLyricsAsync(encoded, cancellationToken);

        if (lyrics is null || lyrics.Lines.Count < MinimumSynchronizedLines)
        {
            return lyrics;
        }

        if (lyrics.Lines.All(line => line.TimestampMillis == 0))
        {
            return lyrics with
            {
                Lines = []
            };
        }

        var synchronized = lyrics.Lines.GroupBy(line => line.TimestampMillis)
            .OrderBy(group => group.Key)
            .Select(group => new TimedLyricLine(group.Key, string.Join("\n", group.Select(line => line.Text))))
            .ToArray();

        return lyrics with
        {
            Lines = synchronized
        };
    }
}
