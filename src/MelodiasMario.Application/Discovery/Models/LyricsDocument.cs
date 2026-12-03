namespace MelodiasMario.Application.Discovery.Models;

/// <summary>Transfers the optional provider text and valid line values before the canonical text fallback is selected.</summary>
/// <param name="Text">The provider text field, including null or whitespace.</param>
/// <param name="Lines">Valid string line fields, or null when the provider did not return a line array.</param>
public sealed record LyricsDocument(string? Text, IReadOnlyList<string?>? Lines);
