using MelodiasMario.Application.Discovery.Ports;

namespace MelodiasMario.Application.Discovery.Lyrics;

/// <summary>Loads lyrics and owns the shared text-to-line fallback without Discord or HTTP presentation.</summary>
/// <param name="provider">The host's existing lyrics provider transport.</param>
public sealed class LyricsService(ILyricsProvider provider)
{
    /// <summary>Prefers provider text, then joins valid line fields when text is blank, preserving null and whitespace outcomes.</summary>
    public async Task<string?> GetAsync(string playableTrackIdentifier, CancellationToken cancellationToken)
    {
        var document = await provider.GetAsync(playableTrackIdentifier, cancellationToken);

        if (document is null)
        {
            return null;
        }

        var text = document.Text;

        if (string.IsNullOrWhiteSpace(text) && document.Lines is not null)
        {
            text = string.Join("\n", document.Lines);
        }

        return text;
    }
}
