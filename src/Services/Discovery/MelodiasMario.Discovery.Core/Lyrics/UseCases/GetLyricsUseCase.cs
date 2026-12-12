namespace MelodiasMario.Discovery.Core.Lyrics.UseCases;

public sealed class GetLyricsUseCase(ILyricsProvider lyricsProvider)
{
    public async Task<string?> ExecuteAsync(string? encoded, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(encoded))
        {
            return null;
        }

        var text = await lyricsProvider.GetTextAsync(encoded, cancellationToken);
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }
}
